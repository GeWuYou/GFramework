// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Enums;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Data;
using GFramework.Game.Serializer;
using GFramework.Game.Setting;
using GFramework.Game.Setting.Events;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Setting;

[TestFixture]
[Category("Unit")]
public sealed class SettingsModelTests
{
    [Test]
    public void GetData_After_Initialize_Should_Register_New_Type_In_Repository()
    {
        var locationProvider = new TestDataLocationProvider();
        var repository = new FakeSettingsDataRepository();
        var model = new SettingsModel<FakeSettingsDataRepository>(locationProvider, repository);


        _ = model.GetData<TestSettingsData>();

        Assert.That(repository.RegisteredTypes, Contains.Key("TestSettingsData"));
        Assert.That(repository.RegisteredTypes["TestSettingsData"], Is.EqualTo(typeof(TestSettingsData)));
    }

    [Test]
    public async Task RegisterMigration_After_Cache_Warmup_Should_Invalidate_Type_Cache()
    {
        var locationProvider = new TestDataLocationProvider();
        var repository = new FakeSettingsDataRepository();
        var model = new SettingsModel<FakeSettingsDataRepository>(locationProvider, repository);

        _ = model.GetData<TestSettingsData>();

        repository.Stored["TestSettingsData"] = new TestSettingsData
        {
            Version = 1,
            Value = "legacy",
        };

        await model.InitializeAsync();
        Assert.That(model.GetData<TestSettingsData>().Version, Is.EqualTo(1));

        model.GetData<TestSettingsData>().Version = 2;
        model.RegisterMigration(new TestSettingsMigration());

        repository.Stored["TestSettingsData"] = new TestSettingsData
        {
            Version = 1,
            Value = "legacy",
        };

        await model.InitializeAsync();

        var current = model.GetData<TestSettingsData>();
        Assert.Multiple(() =>
        {
            Assert.That(current.Version, Is.EqualTo(2));
            Assert.That(current.Value, Is.EqualTo("legacy-migrated"));
        });
    }

    [Test]
    public void RegisterMigration_Should_Reject_Duplicate_FromVersion_For_Same_SettingsType()
    {
        var locationProvider = new TestDataLocationProvider();
        var repository = new FakeSettingsDataRepository();
        var model = new SettingsModel<FakeSettingsDataRepository>(locationProvider, repository);

        model.RegisterMigration(new TestSettingsMigration());

        var exception = Assert.Throws<InvalidOperationException>(() => model.RegisterMigration(new TestSettingsMigration()));

        Assert.That(exception!.Message, Does.Contain("Duplicate settings migration registration"));
    }

    [Test]
    public async Task InitializeAsync_Should_Keep_Current_Instance_When_Migration_Chain_Is_Incomplete()
    {
        var locationProvider = new TestDataLocationProvider();
        var repository = new FakeSettingsDataRepository();
        var model = new SettingsModel<FakeSettingsDataRepository>(locationProvider, repository);

        _ = model.GetData<TestLatestSettingsData>();

        repository.Stored["TestLatestSettingsData"] = new TestLatestSettingsData
        {
            Version = 1,
            Value = "legacy",
        };

        model.RegisterMigration(new TestLatestSettingsMigrationV1ToV2());

        await Assert.CatchAsync<AggregateException>(() => model.InitializeAsync());

        var current = model.GetData<TestLatestSettingsData>();
        Assert.Multiple(() =>
        {
            Assert.That(model.IsInitialized, Is.False);
            Assert.That(current.Version, Is.EqualTo(3));
            Assert.That(current.Value, Is.EqualTo("default-v3"));
        });
    }

    [Test]
    public async Task RegisterMigration_During_Cache_Rebuild_Should_Not_Leave_Stale_Type_Cache()
    {
        var locationProvider = new TestDataLocationProvider();
        var repository = new FakeSettingsDataRepository();
        var model = new SettingsModel<FakeSettingsDataRepository>(locationProvider, repository);

        _ = model.GetData<TestLatestSettingsData>();

        model.RegisterMigration(new TestLatestSettingsMigrationV1ToV2());

        repository.Stored["TestLatestSettingsData"] = new TestLatestSettingsData
        {
            Version = 1,
            Value = "legacy",
        };

        var tasks = StartConcurrentMigrationWork(model);

        var (initializeTask, registerTask) = tasks;

        // The first load may observe the older migration snapshot; that failure must be observable.
        try
        {
            await Task.WhenAll(initializeTask, registerTask);
        }
        catch (AggregateException)
        {
            Assert.That(model.IsInitialized, Is.False);
        }
        await registerTask;

        repository.Stored["TestLatestSettingsData"] = new TestLatestSettingsData
        {
            Version = 1,
            Value = "legacy",
        };

        await model.InitializeAsync();

        var current = model.GetData<TestLatestSettingsData>();
        Assert.Multiple(() =>
        {
            Assert.That(current.Version, Is.EqualTo(3));
            Assert.That(current.Value, Is.EqualTo("legacy-migrated-v3"));
        });
    }

    /// <summary>A failed independent migration cannot commit an otherwise valid section early.</summary>
    [Test]
    public async Task InitializeAsync_WhenAnySectionFails_RetainsAllCurrentData()
    {
        var repository = new FakeSettingsDataRepository();
        var notifications = new List<object>();
        var model = new SettingsModel<FakeSettingsDataRepository>(new TestDataLocationProvider(), repository,
            publishEvent: notifications.Add);
        var simple = model.GetData<TestSettingsData>();
        var latest = model.GetData<TestLatestSettingsData>();
        repository.Stored["TestSettingsData"] = new TestSettingsData { Value = "persisted", Version = 1 };
        repository.Stored["TestLatestSettingsData"] = new TestLatestSettingsData { Value = "legacy", Version = 1 };

        await Assert.CatchAsync<AggregateException>(() => model.InitializeAsync());

        Assert.Multiple(() =>
        {
            Assert.That(simple.Value, Is.EqualTo("default"));
            Assert.That(latest.Value, Is.EqualTo("default-v3"));
            Assert.That(model.IsInitialized, Is.False);
            Assert.That(notifications, Is.Empty);
        });
    }

    /// <summary>A failed save is observable and never publishes an all-saved success notification.</summary>
    [Test]
    public async Task SaveAllAsync_WhenRepositoryFails_PropagatesErrorWithoutSuccessNotification()
    {
        var repository = new Mock<ISettingsDataRepository>();
        repository.Setup(value => value.SaveAllAsync(
            It.IsAny<IEnumerable<(IDataLocation location, IData data)>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromException(new InvalidOperationException("write failed")));
        var notifications = new List<object>();
        var model = new SettingsModel<ISettingsDataRepository>(new TestDataLocationProvider(), repository.Object,
            publishEvent: notifications.Add);
        _ = model.GetData<TestSettingsData>();

        await Assert.CatchAsync<InvalidOperationException>(() => model.SaveAllAsync());

        Assert.That(notifications, Is.Empty);
    }

    /// <summary>
    ///     验证 SaveAllAsync 在通过调度器进入异步写入前捕获脱离快照，
    ///     避免写入进行期间主线程修改实时设置对象污染正在序列化的数据。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_ShouldCaptureDetachedSnapshotOnDispatcherBeforeAsyncPersistence()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var live = model.GetData<TestSettingsData>();
        live.Value = "v1-before-save";
        var capturedInsideDispatcher = false;
        live.OnSnapshotCopied = () => capturedInsideDispatcher = dispatcher.IsExecutingCallback;

        var saveTask = model.SaveAllAsync();
        await WaitForRepositoryStartAsync(saveTask, repository).ConfigureAwait(false);

        // 在异步仓储真正落盘前继续修改实时设置实例，已进入保存队列的快照必须保持旧值。
        live.Value = "v2-mutated-during-save";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            Assert.That(dispatcher.IsExecutingCallback, Is.False);
            Assert.That(capturedInsideDispatcher, Is.True);
            Assert.That(repository.Captured, Contains.Key("TestSettingsData"));
            var saved = (TestSettingsData)repository.Captured["TestSettingsData"];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.Value, Is.EqualTo("v1-before-save"));
            Assert.That(saved.LastModified, Is.EqualTo(live.LastModified));
            Assert.That(live.Value, Is.EqualTo("v2-mutated-during-save"));
        });
    }

    /// <summary>
    ///     验证内置设置类型在生成保存快照时保留源对象的 <see cref="IVersionedData.LastModified" /> 时间戳。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_ShouldPreserveLastModifiedForBuiltInSettingsData()
    {
        var repository = new FakeSettingsDataRepository();
        var model = new SettingsModel<FakeSettingsDataRepository>(new TestDataLocationProvider(), repository);
        var audio = model.GetData<AudioSettings>();
        var graphics = model.GetData<GraphicsSettings>();
        var localization = model.GetData<LocalizationSettings>();

        var originalAudioTimestamp = audio.LastModified;
        var originalGraphicsTimestamp = graphics.LastModified;
        var originalLocalizationTimestamp = localization.LastModified;

        await Task.Delay(25).ConfigureAwait(false);
        await model.SaveAllAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            var savedAudio = (AudioSettings)repository.Stored[nameof(AudioSettings)];
            var savedGraphics = (GraphicsSettings)repository.Stored[nameof(GraphicsSettings)];
            var savedLocalization = (LocalizationSettings)repository.Stored[nameof(LocalizationSettings)];

            Assert.That(savedAudio, Is.Not.SameAs(audio));
            Assert.That(savedGraphics, Is.Not.SameAs(graphics));
            Assert.That(savedLocalization, Is.Not.SameAs(localization));
            Assert.That(savedAudio.LastModified, Is.EqualTo(originalAudioTimestamp));
            Assert.That(savedGraphics.LastModified, Is.EqualTo(originalGraphicsTimestamp));
            Assert.That(savedLocalization.LastModified, Is.EqualTo(originalLocalizationTimestamp));
        });
    }

    /// <summary>
    ///     验证仅通过 <see cref="SettingsModel{TRepository}.RegisterApplicator{T}" /> 注册的设置数据
    ///     在异步保存等待期间被修改时，最终保存结果仍为宿主线程捕获时的快照。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenRegisteredOnlyViaApplicator_ShouldCaptureDetachedSnapshot()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var applicator = new RecordingApplicator();
        applicator.SettingsData.Value = "v1-before-save";
        var originalTimestamp = applicator.SettingsData.LastModified;
        var capturedInsideDispatcher = false;
        applicator.SettingsData.OnSnapshotCopied = () => capturedInsideDispatcher = dispatcher.IsExecutingCallback;
        model.RegisterApplicator(applicator);

        var saveTask = model.SaveAllAsync();
        await WaitForRepositoryStartAsync(saveTask, repository).ConfigureAwait(false);

        applicator.SettingsData.Value = "v2-mutated-during-save";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            Assert.That(dispatcher.IsExecutingCallback, Is.False);
            Assert.That(capturedInsideDispatcher, Is.True);
            var saved = (TestSettingsData)repository.Captured[nameof(TestSettingsData)];
            Assert.That(saved, Is.Not.SameAs(applicator.SettingsData));
            Assert.That(saved.Value, Is.EqualTo("v1-before-save"));
            Assert.That(saved.LastModified, Is.EqualTo(originalTimestamp));
            Assert.That(applicator.SettingsData.Value, Is.EqualTo("v2-mutated-during-save"));
        });
    }

    /// <summary>
    ///     验证无公开无参构造函数的设置数据在实现 <see cref="ICloneable" /> 后，
    ///     通过应用器注册并执行 <see cref="SettingsModel{TRepository}.SaveAllAsync" /> 时会使用 <see cref="ICloneable.Clone" /> 捕获独立快照。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataImplementsICloneable_ShouldPreferCloneAndIsolateMutations()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var live = new CloneableOnlySettingsData("custom-tag", ["v1-tag"]);
        var originalTimestamp = live.LastModified;
        var capturedInsideDispatcher = false;
        live.OnClone = () => capturedInsideDispatcher = dispatcher.IsExecutingCallback;
        model.RegisterApplicator(new CloneableOnlyApplicator(live));

        var saveTask = model.SaveAllAsync();
        await WaitForRepositoryStartAsync(saveTask, repository).ConfigureAwait(false);

        live.Tags.Add("v2-mutated-tag");
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            Assert.That(dispatcher.IsExecutingCallback, Is.False);
            Assert.That(capturedInsideDispatcher, Is.True);
            var saved = (CloneableOnlySettingsData)repository.Captured[nameof(CloneableOnlySettingsData)];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.Tag, Is.EqualTo("custom-tag"));
            Assert.That(saved.LastModified, Is.EqualTo(originalTimestamp));
            Assert.That(saved.Tags, Is.Not.SameAs(live.Tags));
            Assert.That(saved.Tags, Is.EqualTo((string[])["v1-tag"]));
            Assert.That(live.Tags, Is.EqualTo((string[])["v1-tag", "v2-mutated-tag"]));
        });
    }

    /// <summary>
    ///     验证通过 <see cref="SettingsModel{TRepository}.GetData{T}" /> 注册且同时实现 <see cref="ICloneable" /> 的设置类型，
    ///     在保存快照时同样优先走 <see cref="ICloneable.Clone" /> 而非退回 <c>new T() + LoadFrom</c>。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenGetDataTypeImplementsICloneable_ShouldPreferICloneableOverLoadFrom()
    {
        var repository = new FakeSettingsDataRepository();
        var model = new SettingsModel<FakeSettingsDataRepository>(new TestDataLocationProvider(), repository);
        var live = model.GetData<CloneableDefaultCtorSettingsData>();
        live.Items.Add("v1-item");

        await model.SaveAllAsync().ConfigureAwait(false);
        live.Items.Add("v2-mutated-item");

        Assert.Multiple(() =>
        {
            var saved = (CloneableDefaultCtorSettingsData)repository.Stored[nameof(CloneableDefaultCtorSettingsData)];
            Assert.That(live.CloneCount, Is.EqualTo(1));
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.LoadedViaLoadFrom, Is.False);
            Assert.That(saved.Items, Is.EqualTo((string[])["v1-item"]));
        });
    }

    /// <summary>
    ///     验证当 <see cref="ICloneable.Clone" /> 返回 <see langword="null" />、实时实例本身或不兼容类型时，
    ///     <see cref="SettingsModel{TRepository}.SaveAllAsync" /> 会在调用仓储前抛出 <see cref="InvalidOperationException" />。
    /// </summary>
    /// <param name="mode">异常克隆返回模式。</param>
    /// <returns>表示异步断言完成的任务。</returns>
    [TestCase(InvalidCloneMode.ReturnsNull)]
    [TestCase(InvalidCloneMode.ReturnsLiveInstance)]
    [TestCase(InvalidCloneMode.ReturnsIncompatibleType)]
    public async Task SaveAllAsync_WhenICloneableReturnsInvalidSnapshot_ShouldThrowInvalidOperationExceptionBeforeRepository(
        InvalidCloneMode mode)
    {
        var repository = new FailOnSaveRepository();
        var notifications = new List<object>();
        var model = new SettingsModel<FailOnSaveRepository>(
            new TestDataLocationProvider(),
            repository,
            publishEvent: notifications.Add);
        model.RegisterApplicator(new InvalidCloneableApplicator(new InvalidCloneableSettingsData(mode)));

        var ex = await Assert.CatchAsync<InvalidOperationException>(() => model.SaveAllAsync()).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(ex, Is.Not.Null);
            Assert.That(notifications, Is.Empty);
        });
    }

    /// <summary>
    ///     验证既未实现 <see cref="ICloneable" /> 也无公开无参构造函数的应用器设置数据，
    ///     注册与 <see cref="SettingsModel{TRepository}.ApplyAllAsync" /> 仍可正常执行，
    ///     但 <see cref="SettingsModel{TRepository}.SaveAllAsync" /> 会在调用仓储前抛出 <see cref="NotSupportedException" />。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataLacksICloneableAndPublicParameterlessCtor_ShouldThrowNotSupportedExceptionBeforeRepository()
    {
        var paramOnlyRepo = new FailOnSaveRepository();
        var paramNotifications = new List<object>();
        var paramOnlyModel = new SettingsModel<FailOnSaveRepository>(
            new TestDataLocationProvider(),
            paramOnlyRepo,
            publishEvent: paramNotifications.Add);
        paramOnlyModel.RegisterApplicator(new ParameterizedOnlyApplicator(new ParameterizedOnlySettingsData("tag")));

        await paramOnlyModel.ApplyAllAsync().ConfigureAwait(false);
        var paramEx = await Assert.CatchAsync<NotSupportedException>(() => paramOnlyModel.SaveAllAsync()).ConfigureAwait(false);

        var privateCtorRepo = new FailOnSaveRepository();
        var privateCtorModel = new SettingsModel<FailOnSaveRepository>(
            new TestDataLocationProvider(),
            privateCtorRepo);
        privateCtorModel.RegisterApplicator(new PrivateCtorOnlyApplicator(new PrivateCtorOnlySettingsData("tag")));

        var privateEx = await Assert.CatchAsync<NotSupportedException>(() => privateCtorModel.SaveAllAsync()).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(paramEx, Is.Not.Null);
            Assert.That(paramNotifications.OfType<SettingsSavedAllEvent>(), Is.Empty);
            Assert.That(privateEx, Is.Not.Null);
        });
    }

    /// <summary>
    ///     验证通过应用器注册的值类型 <see cref="ISettingsData" />（未实现 <see cref="ICloneable" />）
    ///     可通过默认值实例化与 <c>LoadFrom</c> 捕获脱离快照并隔离后续修改。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataIsValueType_ShouldCaptureDetachedCopyViaLoadFrom()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var applicator = new ValueTypeSettingsApplicator("v1-struct");
        model.RegisterApplicator(applicator);

        var saveTask = model.SaveAllAsync();
        await WaitForRepositoryStartAsync(saveTask, repository).ConfigureAwait(false);

        applicator.UpdateValue("v2-struct-mutated");
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (ValueTypeSettingsData)repository.Captured[nameof(ValueTypeSettingsData)];
            Assert.That(saved.Value, Is.EqualTo("v1-struct"));
            Assert.That(((ValueTypeSettingsData)applicator.Data).Value, Is.EqualTo("v2-struct-mutated"));
        });
    }

    /// <summary>等待受控测试仓储收到保存请求，并在保存任务提前失败或提前结束时直接暴露真实异常。</summary>
    /// <param name="saveTask">正在执行的保存任务。</param>
    /// <param name="repository">受控测试仓储。</param>
    /// <returns>表示仓储已进入保存等待状态的任务。</returns>
    private static async Task WaitForRepositoryStartAsync(
        Task saveTask,
        GatedSettingsDataRepository repository)
    {
        var completed = await Task.WhenAny(repository.Started.Task, saveTask)
            .WaitAsync(TimeSpan.FromSeconds(5))
            .ConfigureAwait(false);
        if (ReferenceEquals(completed, saveTask))
        {
            await saveTask.ConfigureAwait(false);
            Assert.Fail("SaveAllAsync completed before the repository received the snapshot.");
        }
    }

    /// <summary>验证构造函数校验必填依赖且空参数抛出 ArgumentNullException。</summary>
    [Test]
    public void Constructor_ShouldValidateRequiredDependencies()
    {
        var locationProvider = new TestDataLocationProvider();
        var repository = new FakeSettingsDataRepository();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => _ = new SettingsModel<FakeSettingsDataRepository>(null!, repository));
            Assert.Throws<ArgumentNullException>(() => _ = new SettingsModel<FakeSettingsDataRepository>(locationProvider, null!));
        });
    }

    /// <summary>
    ///     验证 <see cref="SettingsModel{TRepository}.RegisterApplicator{T}" /> 拒绝空应用器与空数据应用器，
    ///     且在抛出异常后不残留任何已注册的应用器、数据或仓储类型映射。
    /// </summary>
    [Test]
    public void RegisterApplicator_WhenApplicatorOrDataIsNull_ShouldThrowWithoutMutatingRegistrations()
    {
        var repository = new FakeSettingsDataRepository();
        var model = new SettingsModel<FakeSettingsDataRepository>(new TestDataLocationProvider(), repository);

        Assert.Throws<ArgumentNullException>(() => model.RegisterApplicator<RecordingApplicator>(null!));
        Assert.Multiple(() =>
        {
            Assert.That(model.AllApplicators(), Is.Empty);
            Assert.That(model.AllData(), Is.Empty);
            Assert.That(repository.RegisteredTypes, Is.Empty);
        });

        Assert.Throws<ArgumentException>(() => model.RegisterApplicator(new NullDataApplicator()));
        Assert.Multiple(() =>
        {
            Assert.That(model.AllApplicators(), Is.Empty);
            Assert.That(model.AllData(), Is.Empty);
            Assert.That(repository.RegisteredTypes, Is.Empty);
        });
    }

    /// <summary>验证应用器注册、查询、SaveAllAsync、ApplyAllAsync、Reset 与 ResetAll 的完整生命周期事件。</summary>
    [Test]
    public async Task ApplicatorLifecycle_SaveApplyAndReset_ShouldNotifyAndMutateState()
    {
        var repository = new FakeSettingsDataRepository();
        var notifications = new List<object>();
        var model = new SettingsModel<FakeSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            publishEvent: notifications.Add);

        var applicator = new RecordingApplicator();
        model.RegisterApplicator(applicator);

        Assert.Multiple(() =>
        {
            Assert.That(model.GetApplicator<RecordingApplicator>(), Is.SameAs(applicator));
            Assert.That(model.GetApplicator<FailingApplicator>(), Is.Null);
            Assert.That(model.AllApplicators(), Contains.Item(applicator));
            Assert.That(model.AllData(), Contains.Item(applicator.SettingsData));
        });

        applicator.SettingsData.Value = "custom";
        await model.SaveAllAsync().ConfigureAwait(false);
        await model.ApplyAllAsync().ConfigureAwait(false);
        model.Reset<TestSettingsData>();
        applicator.SettingsData.Value = "dirty";
        model.ResetAll();

        Assert.Multiple(() =>
        {
            Assert.That(applicator.ApplyCount, Is.EqualTo(1));
            Assert.That(applicator.ResetCount, Is.EqualTo(1));
            Assert.That(applicator.SettingsData.Value, Is.EqualTo("default"));
            Assert.That(notifications.OfType<SettingsSavedAllEvent>().Count(), Is.EqualTo(1));
            Assert.That(notifications.OfType<SettingsAppliedAllEvent>().Count(), Is.EqualTo(1));
            Assert.That(notifications.OfType<SettingsResetEvent<TestSettingsData>>().Count(), Is.EqualTo(1));
            Assert.That(notifications.OfType<SettingsResetAllEvent>().Count(), Is.EqualTo(1));
        });
    }

    /// <summary>验证 ApplyAllAsync 在应用器失败时汇总 AggregateException 并不发布成功事件。</summary>
    [Test]
    public async Task ApplyAllAsync_WhenApplicatorFails_ThrowsAggregateExceptionWithoutNotification()
    {
        var notifications = new List<object>();
        var model = new SettingsModel<FakeSettingsDataRepository>(
            new TestDataLocationProvider(),
            new FakeSettingsDataRepository(),
            publishEvent: notifications.Add);
        model.RegisterApplicator(new FailingApplicator());

        var ex = await Assert.CatchAsync<AggregateException>(() => model.ApplyAllAsync()).ConfigureAwait(false);

        Assert.That(ex!.InnerExceptions, Has.Count.EqualTo(1));
        Assert.That(notifications, Is.Empty);
    }

    /// <summary>验证 InitializeAsync 在仓储读取失败或反序列化出不兼容类型时保留当前数据并抛出 AggregateException。</summary>
    [Test]
    public async Task InitializeAsync_WhenLoadFailsOrTypeMismatches_ThrowsAggregateException()
    {
        var failingRepo = new Mock<ISettingsDataRepository>();
        failingRepo.Setup(r => r.LoadAllAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.FromException<IDictionary<string, IData>>(new IOException("disk error")));
        var failingModel = new SettingsModel<ISettingsDataRepository>(new TestDataLocationProvider(), failingRepo.Object);
        _ = failingModel.GetData<TestSettingsData>();

        await Assert.CatchAsync<AggregateException>(() => failingModel.InitializeAsync()).ConfigureAwait(false);

        var mismatchRepo = new FakeSettingsDataRepository();
        var mismatchModel = new SettingsModel<FakeSettingsDataRepository>(new TestDataLocationProvider(), mismatchRepo);
        _ = mismatchModel.GetData<TestSettingsData>();
        mismatchRepo.Stored["TestSettingsData"] = new TestLatestSettingsData();

        await Assert.CatchAsync<AggregateException>(() => mismatchModel.InitializeAsync()).ConfigureAwait(false);
        Assert.That(mismatchModel.IsInitialized, Is.False);
    }

    /// <summary>验证设置迁移器返回非 ISettingsData 或不兼容设置类型时被拒绝。</summary>
    [Test]
    public async Task InitializeAsync_WhenMigrationReturnsInvalidOrIncompatibleData_ThrowsAggregateException()
    {
        var repo1 = new FakeSettingsDataRepository();
        var model1 = new SettingsModel<FakeSettingsDataRepository>(new TestDataLocationProvider(), repo1);
        var current1 = model1.GetData<TestSettingsData>();
        current1.Version = 2;
        repo1.Stored["TestSettingsData"] = new TestSettingsData { Version = 1, Value = "old" };
        model1.RegisterMigration(new NonSettingsDataMigration());

        await Assert.CatchAsync<AggregateException>(() => model1.InitializeAsync()).ConfigureAwait(false);

        var repo2 = new FakeSettingsDataRepository();
        var model2 = new SettingsModel<FakeSettingsDataRepository>(new TestDataLocationProvider(), repo2);
        var current2 = model2.GetData<TestSettingsData>();
        current2.Version = 2;
        repo2.Stored["TestSettingsData"] = new TestSettingsData { Version = 1, Value = "old" };
        model2.RegisterMigration(new WrongTypeMigration());

        await Assert.CatchAsync<AggregateException>(() => model2.InitializeAsync()).ConfigureAwait(false);
    }

    /// <summary>
    ///     验证所有 5 个内置设置数据类型经由真实 <see cref="JsonSerializer" /> 序列化与反序列化后，
    ///     具备 <c>private set</c> 的 <c>Version</c> 与 <c>LastModified</c> 均通过 <c>[JsonInclude]</c> 完整保留。
    /// </summary>
    [Test]
    public void BuiltInSettings_JsonSerializer_ShouldRoundTripVersionAndLastModified()
    {
        var serializer = new JsonSerializer();
        var expectedTimestamp = new DateTime(2024, 6, 15, 12, 34, 56, DateTimeKind.Utc);
        const string expectedTimestampIso = "2024-06-15T12:34:56Z";

        var accessibilityJson = $$"""{"ReducedMotion":true,"Version":3,"LastModified":"{{expectedTimestampIso}}"}""";
        var audioJson = $$"""{"MasterVolume":0.5,"Version":4,"LastModified":"{{expectedTimestampIso}}"}""";
        var graphicsJson = $$"""{"ResolutionWidth":2560,"Version":5,"LastModified":"{{expectedTimestampIso}}"}""";
        var inputJson = $$"""{"Overrides":{},"Version":6,"LastModified":"{{expectedTimestampIso}}"}""";
        var localizationJson = $$"""{"Language":"en-US","Version":7,"LastModified":"{{expectedTimestampIso}}"}""";

        var accessibility = serializer.Deserialize<AccessibilitySettings>(
            serializer.Serialize(serializer.Deserialize<AccessibilitySettings>(accessibilityJson)));
        var audio = serializer.Deserialize<AudioSettings>(
            serializer.Serialize(serializer.Deserialize<AudioSettings>(audioJson)));
        var graphics = serializer.Deserialize<GraphicsSettings>(
            serializer.Serialize(serializer.Deserialize<GraphicsSettings>(graphicsJson)));
        var input = serializer.Deserialize<InputBindingsSettings>(
            serializer.Serialize(serializer.Deserialize<InputBindingsSettings>(inputJson)));
        var localization = serializer.Deserialize<LocalizationSettings>(
            serializer.Serialize(serializer.Deserialize<LocalizationSettings>(localizationJson)));

        Assert.Multiple(() =>
        {
            Assert.That(accessibility.Version, Is.EqualTo(3));
            Assert.That(accessibility.LastModified, Is.EqualTo(expectedTimestamp));
            Assert.That(accessibility.ReducedMotion, Is.True);

            Assert.That(audio.Version, Is.EqualTo(4));
            Assert.That(audio.LastModified, Is.EqualTo(expectedTimestamp));
            Assert.That(audio.MasterVolume, Is.EqualTo(0.5f));

            Assert.That(graphics.Version, Is.EqualTo(5));
            Assert.That(graphics.LastModified, Is.EqualTo(expectedTimestamp));
            Assert.That(graphics.ResolutionWidth, Is.EqualTo(2560));

            Assert.That(input.Version, Is.EqualTo(6));
            Assert.That(input.LastModified, Is.EqualTo(expectedTimestamp));

            Assert.That(localization.Version, Is.EqualTo(7));
            Assert.That(localization.LastModified, Is.EqualTo(expectedTimestamp));
            Assert.That(localization.Language, Is.EqualTo("en-US"));
        });
    }

    /// <summary>
    ///     验证使用真实 <see cref="JsonSerializer" /> 与 <see cref="UnifiedSettingsDataRepository" /> 加载持久化 JSON 时，
    ///     旧版本号会真实触发 <see cref="SettingsModel{TRepository}" /> 迁移链，而高于当前运行时的版本号会被拒绝。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SettingsModel_WithRealJsonSerializer_ShouldTriggerMigrationAndRejectNewerVersion()
    {
        var serializer = new JsonSerializer();
        var locationProvider = new DefaultSettingsLocationProvider();

        // 1) 旧版本 JSON（Version = 0）必须触发 AudioSettings 的 0 -> 1 迁移器。
        var legacyStorage = new InMemoryStorage(serializer);
        const string legacyUnifiedJson =
            """{"Version":1,"Sections":{"audio":"{\"MasterVolume\":0.4,\"Version\":0,\"LastModified\":\"2024-06-15T12:34:56Z\"}"}}""";
        await legacyStorage.WriteSnapshotAsync(
            "user://settings.json",
            new StorageSnapshot(Encoding.UTF8.GetBytes(legacyUnifiedJson))).ConfigureAwait(false);

        using var legacyRepository = new UnifiedSettingsDataRepository(
            legacyStorage,
            serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false },
            "user://settings.json");
        var legacyModel = new SettingsModel<UnifiedSettingsDataRepository>(locationProvider, legacyRepository);
        var migration = new AudioSettingsV0ToV1Migration();
        legacyModel.RegisterMigration(migration);
        var legacyAudio = legacyModel.GetData<AudioSettings>();

        await legacyModel.InitializeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(migration.Invoked, Is.True);
            Assert.That(legacyAudio.Version, Is.EqualTo(1));
            Assert.That(legacyAudio.MasterVolume, Is.EqualTo(0.8f));
        });

        // 2) 新版本 JSON（Version = 99）必须被 SettingsModel 拒绝，并保留当前默认值。
        var newerStorage = new InMemoryStorage(serializer);
        const string newerUnifiedJson =
            """{"Version":1,"Sections":{"audio":"{\"MasterVolume\":0.2,\"Version\":99,\"LastModified\":\"2024-06-15T12:34:56Z\"}"}}""";
        await newerStorage.WriteSnapshotAsync(
            "user://settings.json",
            new StorageSnapshot(Encoding.UTF8.GetBytes(newerUnifiedJson))).ConfigureAwait(false);

        using var newerRepository = new UnifiedSettingsDataRepository(
            newerStorage,
            serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false },
            "user://settings.json");
        var newerModel = new SettingsModel<UnifiedSettingsDataRepository>(locationProvider, newerRepository);
        var newerAudio = newerModel.GetData<AudioSettings>();

        var ex = await Assert.CatchAsync<AggregateException>(() => newerModel.InitializeAsync()).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(ex, Is.Not.Null);
            Assert.That(newerModel.IsInitialized, Is.False);
            Assert.That(newerAudio.Version, Is.EqualTo(1));
            Assert.That(newerAudio.MasterVolume, Is.EqualTo(1.0f));
        });
    }

    /// <summary>Starts cache rebuild and registration while the shared migration lock is held.</summary>
    private static (Task InitializeTask, Task RegisterTask) StartConcurrentMigrationWork(
        SettingsModel<FakeSettingsDataRepository> model)
    {
        var lockField = typeof(SettingsModel<FakeSettingsDataRepository>)
            .GetField("_migrationMapLock", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(lockField, Is.Not.Null);

        var migrationMapLock = lockField!.GetValue(model);
        Assert.That(migrationMapLock, Is.Not.Null);

        return WithSynchronizationLockHeld(migrationMapLock!, () =>
        {
            var initializeTask = Task.Run(() => model.InitializeAsync());
            var registerTask = Task.Run(() => model.RegisterMigration(new TestLatestSettingsMigrationV2ToV3()));

            Thread.Sleep(50);

            Assert.Multiple(() =>
            {
                Assert.That(initializeTask.IsCompleted, Is.False);
                Assert.That(registerTask.IsCompleted, Is.False);
            });

            return (initializeTask, registerTask);
        });
    }

    /// <summary>
    ///     以与被测代码相同的同步原语持有反射获取到的锁对象，避免在 .NET 9+ 上把 <see cref="System.Threading.Lock" />
    ///     退化成 <see cref="Monitor" /> 语义，导致并发测试误判。
    /// </summary>
    /// <param name="syncRoot">通过反射读取到的私有锁字段。</param>
    /// <typeparam name="TResult">持锁代码返回的结果类型。</typeparam>
    /// <param name="action">持锁期间执行的断言与并发调度逻辑。</param>
    /// <returns>持锁代码的返回值。</returns>
    private static TResult WithSynchronizationLockHeld<TResult>(object syncRoot, Func<TResult> action)
    {
        ArgumentNullException.ThrowIfNull(syncRoot);
        ArgumentNullException.ThrowIfNull(action);

#if NET9_0_OR_GREATER
        if (syncRoot is System.Threading.Lock typedLock)
        {
            using (typedLock.EnterScope())
            {
                return action();
            }
        }
#endif

        lock (syncRoot)
        {
            return action();
        }
    }

    /// <summary>描述 <see cref="InvalidCloneableSettingsData" /> 的异常克隆返回模式。</summary>
    public enum InvalidCloneMode
    {
        /// <summary>返回 <see langword="null" />。</summary>
        ReturnsNull,

        /// <summary>返回实时对象本身。</summary>
        ReturnsLiveInstance,

        /// <summary>返回不兼容的设置类型实例。</summary>
        ReturnsIncompatibleType,
    }

    private sealed class TestSettingsData : ISettingsData
    {
        public string Value { get; set; } = "default";

        public int Version { get; set; } = 1;

        public DateTime LastModified { get; private set; } = DateTime.UtcNow;

        /// <summary>当作为 <see cref="LoadFrom" /> 源对象被复制时触发的观测回调。</summary>
        public Action? OnSnapshotCopied
        {
            get; set;
        }

        public void Reset()
        {
            Value = "default";
            Version = 1;
        }

        public void LoadFrom(ISettingsData source)
        {
            if (source is not TestSettingsData data)
            {
                return;
            }

            data.OnSnapshotCopied?.Invoke();
            Value = data.Value;
            Version = data.Version;
            LastModified = data.LastModified;
        }
    }

    private sealed class TestSettingsMigration : ISettingsMigration
    {
        public Type SettingsType => typeof(TestSettingsData);

        public int FromVersion => 1;

        public int ToVersion => 2;

        public ISettingsSection Migrate(ISettingsSection oldData)
        {
            var data = (TestSettingsData)oldData;
            return new TestSettingsData
            {
                Version = 2,
                Value = $"{data.Value}-migrated",
            };
        }
    }

    private sealed class TestLatestSettingsData : ISettingsData
    {
        public string Value { get; set; } = "default-v3";

        public int Version { get; set; } = 3;

        public DateTime LastModified { get; private set; } = DateTime.UtcNow;

        public void Reset()
        {
            Value = "default-v3";
            Version = 3;
        }

        public void LoadFrom(ISettingsData source)
        {
            if (source is not TestLatestSettingsData data)
            {
                return;
            }

            Value = data.Value;
            Version = data.Version;
            LastModified = data.LastModified;
        }
    }

    private sealed class TestLatestSettingsMigrationV1ToV2 : ISettingsMigration
    {
        public Type SettingsType => typeof(TestLatestSettingsData);

        public int FromVersion => 1;

        public int ToVersion => 2;

        public ISettingsSection Migrate(ISettingsSection oldData)
        {
            var data = (TestLatestSettingsData)oldData;
            return new TestLatestSettingsData
            {
                Version = 2,
                Value = $"{data.Value}-migrated",
            };
        }
    }

    private sealed class TestLatestSettingsMigrationV2ToV3 : ISettingsMigration
    {
        public Type SettingsType => typeof(TestLatestSettingsData);

        public int FromVersion => 2;

        public int ToVersion => 3;

        public ISettingsSection Migrate(ISettingsSection oldData)
        {
            var data = (TestLatestSettingsData)oldData;
            return new TestLatestSettingsData
            {
                Version = 3,
                Value = $"{data.Value}-v3",
            };
        }
    }

    /// <summary>记录调度调用次数与回调执行范围的内联调度器。</summary>
    private sealed class RecordingDispatcher : IGameDispatcher
    {
        /// <summary>获取调度执行次数。</summary>
        public int InvokeCount
        {
            get; private set;
        }

        /// <summary>指示当前是否正处于调度回调执行范围内。</summary>
        public bool IsExecutingCallback
        {
            get; private set;
        }

        /// <inheritdoc />
        public async Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            InvokeCount++;
            IsExecutingCallback = true;
            try
            {
                await callback().ConfigureAwait(false);
            }
            finally
            {
                IsExecutingCallback = false;
            }
        }
    }

    /// <summary>无公开无参构造函数但显式实现 <see cref="ICloneable" /> 的测试设置数据。</summary>
    /// <param name="tag">构造期注入的只读标签。</param>
    /// <param name="tags">初始可变标签集合。</param>
    /// <param name="lastModified">可选时间戳，未指定时使用当前 UTC 时间。</param>
    private sealed class CloneableOnlySettingsData(
        string tag,
        IEnumerable<string> tags,
        DateTime? lastModified = null) : ISettingsData, ICloneable
    {
        /// <summary>获取构造期注入的只读标签。</summary>
        public string Tag { get; } = tag;

        /// <summary>获取可变标签列表。</summary>
        public List<string> Tags { get; } = [.. tags];

        /// <summary>当调用 <see cref="Clone" /> 时触发的观测回调。</summary>
        public Action? OnClone
        {
            get; set;
        }

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = lastModified ?? DateTime.UtcNow;

        /// <inheritdoc />
        public object Clone()
        {
            OnClone?.Invoke();
            return new CloneableOnlySettingsData(Tag, [.. Tags], LastModified)
            {
                Version = Version,
            };
        }

        /// <inheritdoc />
        public void Reset() => Tags.Clear();

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not CloneableOnlySettingsData other)
            {
                return;
            }

            Tags.Clear();
            Tags.AddRange(other.Tags);
            Version = other.Version;
        }
    }

    /// <summary>持有 <see cref="CloneableOnlySettingsData" /> 的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class CloneableOnlyApplicator(CloneableOnlySettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(CloneableOnlySettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>同时具备公开无参构造函数与 <see cref="ICloneable" /> 的测试设置数据。</summary>
    private sealed class CloneableDefaultCtorSettingsData : ISettingsData, ICloneable
    {
        /// <summary>获取可变条目列表。</summary>
        public List<string> Items { get; } = [];

        /// <summary>获取当前实例调用 <see cref="Clone" /> 的次数。</summary>
        public int CloneCount
        {
            get; private set;
        }

        /// <summary>指示当前实例是否通过 <see cref="LoadFrom" /> 填充。</summary>
        public bool LoadedViaLoadFrom
        {
            get; private set;
        }

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; private set; } = DateTime.UtcNow;

        /// <inheritdoc />
        public object Clone()
        {
            CloneCount++;
            var copy = new CloneableDefaultCtorSettingsData
            {
                Version = Version,
                LastModified = LastModified,
            };
            copy.Items.AddRange(Items);
            return copy;
        }

        /// <inheritdoc />
        public void Reset() => Items.Clear();

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not CloneableDefaultCtorSettingsData other)
            {
                return;
            }

            LoadedViaLoadFrom = true;
            Items.Clear();
            Items.AddRange(other.Items);
            Version = other.Version;
            LastModified = other.LastModified;
        }
    }

    /// <summary>按指定违规模式返回无效克隆结果的测试设置数据。</summary>
    /// <param name="mode">违规克隆模式。</param>
    private sealed class InvalidCloneableSettingsData(InvalidCloneMode mode) : ISettingsData, ICloneable
    {
        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public object Clone() => mode switch
        {
            InvalidCloneMode.ReturnsNull => null!,
            InvalidCloneMode.ReturnsLiveInstance => this,
            InvalidCloneMode.ReturnsIncompatibleType => new TestSettingsData(),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unexpected invalid clone mode."),
        };

        /// <inheritdoc />
        public void Reset()
        {
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is InvalidCloneableSettingsData other)
            {
                Version = other.Version;
            }
        }
    }

    /// <summary>持有 <see cref="InvalidCloneableSettingsData" /> 的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class InvalidCloneableApplicator(InvalidCloneableSettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(InvalidCloneableSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>仅提供带参构造函数且未实现 <see cref="ICloneable" /> 的测试设置数据。</summary>
    /// <param name="tag">构造期标签。</param>
    private sealed class ParameterizedOnlySettingsData(string tag) : ISettingsData
    {
        /// <summary>获取构造期标签。</summary>
        public string Tag { get; } = tag;

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is ParameterizedOnlySettingsData other)
            {
                Version = other.Version;
            }
        }
    }

    /// <summary>持有 <see cref="ParameterizedOnlySettingsData" /> 的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class ParameterizedOnlyApplicator(ParameterizedOnlySettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(ParameterizedOnlySettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>仅有私有无参构造函数且未实现 <see cref="ICloneable" /> 的测试设置数据。</summary>
    /// <param name="tag">构造期标签。</param>
    private sealed class PrivateCtorOnlySettingsData(string tag) : ISettingsData
    {
        /// <summary>私有无参构造函数不应被公开快照契约静默调用。</summary>
        private PrivateCtorOnlySettingsData()
            : this("private-default")
        {
        }

        /// <summary>获取构造期标签。</summary>
        public string Tag { get; } = tag;

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is PrivateCtorOnlySettingsData other)
            {
                Version = other.Version;
            }
        }
    }

    /// <summary>持有 <see cref="PrivateCtorOnlySettingsData" /> 的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class PrivateCtorOnlyApplicator(PrivateCtorOnlySettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(PrivateCtorOnlySettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>未实现 <see cref="ICloneable" /> 的值类型测试设置数据。</summary>
    /// <param name="value">初始值。</param>
    private struct ValueTypeSettingsData(string value) : ISettingsData
    {
        /// <summary>获取或设置可变测试值。</summary>
        public string Value { get; set; } = value;

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; private set; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
            Value = "default";
            Version = 1;
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not ValueTypeSettingsData other)
            {
                return;
            }

            Value = other.Value;
            Version = other.Version;
            LastModified = other.LastModified;
        }
    }

    /// <summary>持有已装箱值类型设置数据的测试应用器。</summary>
    /// <param name="initialValue">初始值。</param>
    private sealed class ValueTypeSettingsApplicator(string initialValue) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data { get; } = new ValueTypeSettingsData(initialValue);

        /// <inheritdoc />
        public Type DataType => typeof(ValueTypeSettingsData);

        /// <summary>在仓储等待期间直接修改已装箱的实时结构体状态。</summary>
        /// <param name="newValue">新值。</param>
        public void UpdateValue(string newValue) => Data.LoadFrom(new ValueTypeSettingsData(newValue));

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => Data.Reset();
    }

    /// <summary>当负向测试中仓储被误调用时立即断言失败的测试仓储。</summary>
    private sealed class FailOnSaveRepository : ISettingsDataRepository
    {
        /// <inheritdoc />
        public Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
            where T : class, IData, new() => Task.FromResult(new T());

        /// <inheritdoc />
        public Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
            where T : class, IData
        {
            Assert.Fail("SaveAsync should not have been invoked when snapshot capture fails.");
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        /// <inheritdoc />
        public Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        /// <inheritdoc />
        public Task SaveAllAsync(
            IEnumerable<(IDataLocation location, IData data)> dataList,
            CancellationToken cancellationToken = default)
        {
            Assert.Fail("SaveAllAsync should not have been invoked when snapshot capture fails.");
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IDictionary<string, IData>>(new Dictionary<string, IData>(StringComparer.Ordinal));

        /// <inheritdoc />
        public void RegisterDataType(IDataLocation location, Type type)
        {
        }
    }

    /// <summary>可暂停提交的测试设置仓储，用于验证 SaveAllAsync 是否捕获了脱离快照。</summary>
    private sealed class GatedSettingsDataRepository : ISettingsDataRepository
    {
        /// <summary>当 SaveAllAsync 进入仓储时完成的信号。</summary>
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>控制仓储放行写入完成的信号。</summary>
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>获取仓储在放行后读取到的数据对象快照。</summary>
        public Dictionary<string, IData> Captured { get; } = new(StringComparer.Ordinal);

        /// <inheritdoc />
        public Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
            where T : class, IData, new() => Task.FromResult(new T());

        /// <inheritdoc />
        public Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
            where T : class, IData => Task.CompletedTask;

        /// <inheritdoc />
        public Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        /// <inheritdoc />
        public Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        /// <inheritdoc />
        public async Task SaveAllAsync(
            IEnumerable<(IDataLocation location, IData data)> dataList,
            CancellationToken cancellationToken = default)
        {
            var materialized = dataList.ToArray();
            Started.TrySetResult();
            await Release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            foreach (var (location, data) in materialized)
            {
                Captured[location.Key] = data;
            }
        }

        /// <inheritdoc />
        public Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IDictionary<string, IData>>(new Dictionary<string, IData>(StringComparer.Ordinal));

        /// <inheritdoc />
        public void RegisterDataType(IDataLocation location, Type type)
        {
        }
    }

    private sealed class FakeSettingsDataRepository : ISettingsDataRepository
    {
        public Dictionary<string, Type> RegisteredTypes { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, IData> Stored { get; } = new(StringComparer.Ordinal);

        public Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default) where T : class, IData, new()
        {
            return Task.FromResult(Stored.TryGetValue(location.Key, out var data) ? (T)data : new T());
        }

        public Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default) where T : class, IData
        {
            Stored[location.Key] = data;
            return Task.CompletedTask;
        }

        public Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Stored.ContainsKey(location.Key));
        }

        public Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default)
        {
            Stored.Remove(location.Key);
            return Task.CompletedTask;
        }

        public Task SaveAllAsync(IEnumerable<(IDataLocation location, IData data)> dataList, CancellationToken cancellationToken = default)
        {
            foreach (var (location, data) in dataList)
            {
                Stored[location.Key] = data;
            }

            return Task.CompletedTask;
        }

        public Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default)
        {
            IDictionary<string, IData> snapshot = new Dictionary<string, IData>(Stored, StringComparer.Ordinal);
            return Task.FromResult(snapshot);
        }

        public void RegisterDataType(IDataLocation location, Type type)
        {
            RegisteredTypes[location.Key] = type;
        }
    }

    private sealed class TestDataLocationProvider : IDataLocationProvider
    {
        public IDataLocation GetLocation(Type type)
        {
            return new TestDataLocation(type.Name);
        }
    }

    private sealed class TestDataLocation(string key) : IDataLocation
    {
        public string Key { get; } = key;

        public StorageKinds Kinds => StorageKinds.Memory;

        public string? Namespace => "tests";

        public IReadOnlyDictionary<string, string>? Metadata => null;
    }

    /// <summary>记录应用与重置调用次数的测试应用器。</summary>
    private sealed class RecordingApplicator : IResetApplyAbleSettings
    {
        /// <summary>获取关联的测试设置数据实例。</summary>
        public TestSettingsData SettingsData
        {
            get;
        } = new();

        /// <summary>获取应用调用次数。</summary>
        public int ApplyCount
        {
            get; private set;
        }

        /// <summary>获取重置调用次数。</summary>
        public int ResetCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public ISettingsData Data => SettingsData;

        /// <inheritdoc />
        public Type DataType => typeof(TestSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default)
        {
            ApplyCount++;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public void Reset()
        {
            ResetCount++;
            SettingsData.Reset();
        }
    }

    /// <summary>总是抛出异常的测试应用器。</summary>
    private sealed class FailingApplicator : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data
        {
            get;
        } = new TestSettingsData();

        /// <inheritdoc />
        public Type DataType => typeof(TestSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) =>
            Task.FromException(new InvalidOperationException("apply-error"));

        /// <inheritdoc />
        public void Reset()
        {
        }
    }

    /// <summary>暴露 <see langword="null" /> 数据的测试应用器，用于验证注册参数校验。</summary>
    private sealed class NullDataApplicator : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => null!;

        /// <inheritdoc />
        public Type DataType => typeof(TestSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset()
        {
        }
    }

    /// <summary>仅实现 ISettingsSection 而不实现 ISettingsData 的测试片段。</summary>
    private sealed class RawSection : ISettingsSection;

    /// <summary>返回非 ISettingsData 的错误迁移器。</summary>
    private sealed class NonSettingsDataMigration : ISettingsMigration
    {
        /// <inheritdoc />
        public Type SettingsType => typeof(TestSettingsData);

        /// <inheritdoc />
        public int FromVersion => 1;

        /// <inheritdoc />
        public int ToVersion => 2;

        /// <inheritdoc />
        public ISettingsSection Migrate(ISettingsSection oldData) => new RawSection();
    }

    /// <summary>返回不兼容设置类型的错误迁移器。</summary>
    private sealed class WrongTypeMigration : ISettingsMigration
    {
        /// <inheritdoc />
        public Type SettingsType => typeof(TestSettingsData);

        /// <inheritdoc />
        public int FromVersion => 1;

        /// <inheritdoc />
        public int ToVersion => 2;

        /// <inheritdoc />
        public ISettingsSection Migrate(ISettingsSection oldData) => new TestLatestSettingsData { Version = 2 };
    }

    /// <summary>用于验证真实 JSON 反序列化后旧版 <see cref="AudioSettings" /> 迁移触发的测试迁移器。</summary>
    private sealed class AudioSettingsV0ToV1Migration : ISettingsMigration
    {
        /// <summary>获取迁移器是否已被调用。</summary>
        public bool Invoked
        {
            get; private set;
        }

        /// <inheritdoc />
        public Type SettingsType => typeof(AudioSettings);

        /// <inheritdoc />
        public int FromVersion => 0;

        /// <inheritdoc />
        public int ToVersion => 1;

        /// <inheritdoc />
        public ISettingsSection Migrate(ISettingsSection oldData)
        {
            Invoked = true;
            var source = (AudioSettings)oldData;
            return new AudioSettings
            {
                MasterVolume = source.MasterVolume * 2.0f,
                BgmVolume = source.BgmVolume,
                SfxVolume = source.SfxVolume,
                UiVolume = source.UiVolume,
                AmbientVolume = source.AmbientVolume,
                MasterMuted = source.MasterMuted,
                MuteWhenUnfocused = source.MuteWhenUnfocused,
            };
        }
    }
}
