// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using System.Threading;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Enums;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Setting;
using GFramework.Game.Setting.Events;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Setting;

/// <summary>验证 <see cref="SettingsModel{TRepository}" /> 的初始化、快照克隆、合并落盘与生命周期释放契约。</summary>
[TestFixture]
[Category("Unit")]
public sealed class SettingsModelTests
{
    /// <summary>验证通过 <see cref="SettingsModel{TRepository}.GetData{T}" /> 注册的新设置类型会同步登记至仓储。</summary>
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

    /// <summary>验证连续保存请求合并落盘，StopAsync 与 DisposeAsync 阻止新修改、排空写入且仅释放一次独占资源。</summary>
    [Test]
    public async Task StopAndDisposeAsync_Should_DrainLatestChangesAndDisposeOwnedResourceOnce()
    {
        var repository = new GatedSettingsDataRepository();
        var owned = new Mock<IDisposable>();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            ownedResource: owned.Object);
        var data = model.GetData<TestSettingsData>();
        data.Value = "v1";

        await model.InitializeAsync().ConfigureAwait(false);
        Assert.That(model.IsAcceptingChanges, Is.True);

        var firstSave = model.RequestSaveAsync();
        await WaitForRepositoryStartAsync(firstSave, repository).ConfigureAwait(false);

        data.Value = "v2";
        var secondSave = model.RequestSaveAsync();
        Assert.That(secondSave, Is.SameAs(firstSave));

        var closeTask = model.DisposeAsync().AsTask();
        Assert.Multiple(() =>
        {
            Assert.That(closeTask.IsCompleted, Is.False);
            Assert.That(model.IsAcceptingChanges, Is.False);
        });
        Assert.Throws<InvalidOperationException>(() => _ = model.RequestSaveAsync());
        owned.Verify(resource => resource.Dispose(), Times.Never);

        repository.Release.TrySetResult();
        await closeTask.ConfigureAwait(false);
        await model.DisposeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(repository.SaveCount, Is.EqualTo(2));
            Assert.That(((TestSettingsData)repository.Captured["TestSettingsData"]).Value, Is.EqualTo("v2"));
        });
        owned.Verify(resource => resource.Dispose(), Times.Once);
    }

    /// <summary>验证直接调用 <see cref="SettingsModel{TRepository}.SaveAllAsync" /> 仍在落盘时，<see cref="SettingsModel{TRepository}.DisposeAsync" /> 会排空在途保存后再释放门闸与独占资源。</summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task DisposeAsync_ShouldDrainInFlightDirectSaveAllAsyncBeforeDisposingResources()
    {
        var repository = new GatedSettingsDataRepository();
        var owned = new Mock<IDisposable>();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            ownedResource: owned.Object);
        var data = model.GetData<TestSettingsData>();
        data.Value = "direct-v1";

        var directSaveTask = model.SaveAllAsync();
        await WaitForRepositoryStartAsync(directSaveTask, repository).ConfigureAwait(false);

        var disposeTask = model.DisposeAsync().AsTask();
        Assert.Multiple(() =>
        {
            Assert.That(disposeTask.IsCompleted, Is.False);
            Assert.That(model.IsAcceptingChanges, Is.False);
        });
        _ = Assert.ThrowsAsync<InvalidOperationException>(() => model.SaveAllAsync());
        owned.Verify(resource => resource.Dispose(), Times.Never);

        repository.Release.TrySetResult();
        await Task.WhenAll(directSaveTask, disposeTask).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(repository.SaveCount, Is.EqualTo(1));
            Assert.That(((TestSettingsData)repository.Captured["TestSettingsData"]).Value, Is.EqualTo("direct-v1"));
        });
        owned.Verify(resource => resource.Dispose(), Times.Once);
    }

    /// <summary>验证继承自内置设置类（如 <see cref="AudioSettings" />）且未重写 <see cref="ICloneable.Clone" /> 的子类可以正常捕获快照并保存。</summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenDerivedBuiltInSettingsDataRegistered_ShouldCloneAndPersistDerivedState()
    {
        var repository = new FakeSettingsDataRepository();
        var model = new SettingsModel<FakeSettingsDataRepository>(new TestDataLocationProvider(), repository);
        var customAudio = model.GetData<CustomAudioSettings>();
        customAudio.MasterVolume = 0.65f;
        customAudio.VoiceVolume = 0.42f;

        await model.SaveAllAsync().ConfigureAwait(false);
        customAudio.MasterVolume = 0.1f;
        customAudio.VoiceVolume = 0.05f;

        Assert.Multiple(() =>
        {
            Assert.That(repository.Stored, Contains.Key(nameof(CustomAudioSettings)));
            var saved = repository.Stored[nameof(CustomAudioSettings)] as CustomAudioSettings;
            Assert.That(saved, Is.Not.Null);
            Assert.That(saved, Is.Not.SameAs(customAudio));
            Assert.That(saved!.MasterVolume, Is.EqualTo(0.65f));
            Assert.That(saved.VoiceVolume, Is.EqualTo(0.42f));
        });
    }

    /// <summary>验证初始化失败后可重试、并发 InitializeAsync 去重，以及初始化期间调用 StopAsync 会汇合并拒绝新初始化。</summary>
    [Test]
    public async Task InitializeAsync_Should_RetryAfterFailure_DeduplicateConcurrentCalls_AndJoinStop()
    {
        var gate = new TaskCompletionSource<IDictionary<string, IData>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var loadCalls = 0;
        var repository = new Mock<ISettingsDataRepository>();
        repository
            .Setup(r => r.LoadAllAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                loadCalls++;
                return loadCalls == 1
                    ? Task.FromException<IDictionary<string, IData>>(new IOException("transient load error"))
                    : gate.Task;
            });

        await using var model = new SettingsModel<ISettingsDataRepository>(
            new TestDataLocationProvider(),
            repository.Object);
        _ = model.GetData<TestSettingsData>();

        await Assert.CatchAsync<AggregateException>(() => model.InitializeAsync()).ConfigureAwait(false);
        Assert.That(model.IsInitialized, Is.False);

        var init1 = model.InitializeAsync();
        var init2 = model.InitializeAsync();
        Assert.That(init2, Is.SameAs(init1));

        var stopTask = model.StopAsync();
        Assert.Multiple(() =>
        {
            Assert.That(model.IsAcceptingChanges, Is.False);
            Assert.That(stopTask.IsCompleted, Is.False);
        });
        Assert.Throws<InvalidOperationException>(() => _ = model.InitializeAsync());

        gate.SetResult(new Dictionary<string, IData>(StringComparer.Ordinal));
        await Task.WhenAll(init1, stopTask).ConfigureAwait(false);
        Assert.That(loadCalls, Is.EqualTo(2));
    }

    /// <summary>
    ///     验证 <see cref="SettingsModel{TRepository}.InitializeAsync" /> 将 <c>LoadFrom</c> 与 <see cref="SettingsInitializedEvent" />
    ///     经由调度器封送回宿主主线程，且并发调用方 A 取消自身令牌时不会中止调用方 B 共享的初始化任务。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task InitializeAsync_ShouldMarshalApplyAndEventThroughDispatcher_AndIsolateCallerCancellation()
    {
        var loadGate = new TaskCompletionSource<IDictionary<string, IData>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var repository = new Mock<ISettingsDataRepository>();
        repository
            .Setup(r => r.LoadAllAsync(It.IsAny<CancellationToken>()))
            .Returns(loadGate.Task);

        var dispatcher = new RecordingDispatcher();
        var loadedInsideDispatcher = false;
        var eventPublishedInsideDispatcher = false;
        var model = new SettingsModel<ISettingsDataRepository>(
            new TestDataLocationProvider(),
            repository.Object,
            publishEvent: evt =>
            {
                if (evt is SettingsInitializedEvent)
                {
                    eventPublishedInsideDispatcher = dispatcher.IsExecutingCallback;
                }
            },
            dispatcher: dispatcher);

        var data = model.GetData<TestSettingsData>();
        data.OnLoaded = () => loadedInsideDispatcher = dispatcher.IsExecutingCallback;

        using var callerACts = new CancellationTokenSource();
        var callerA = model.InitializeAsync(callerACts.Token);
        var callerB = model.InitializeAsync(CancellationToken.None);

        await callerACts.CancelAsync().ConfigureAwait(false);
        _ = await Assert.CatchAsync<OperationCanceledException>(() => callerA).ConfigureAwait(false);

        loadGate.SetResult(new Dictionary<string, IData>(StringComparer.Ordinal)
        {
            ["TestSettingsData"] = new TestSettingsData { Value = "from-disk", Version = 1 },
        });

        await callerB.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(model.IsInitialized, Is.True);
            Assert.That(data.Value, Is.EqualTo("from-disk"));
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            Assert.That(loadedInsideDispatcher, Is.True);
            Assert.That(eventPublishedInsideDispatcher, Is.True);
        });

        await model.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>验证保存失败后通过 DiscardPending 可释放独占资源，且在途保存失败时不会清除放弃后的新修改。</summary>
    [Test]
    public async Task DiscardPending_Should_AllowDisposeAfterFailure_AndPreservePostDiscardChanges()
    {
        var owned = new Mock<IDisposable>();
        var failingRepo = new Mock<ISettingsDataRepository>();
        failingRepo
            .Setup(r => r.SaveAllAsync(It.IsAny<IEnumerable<(IDataLocation location, IData data)>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromException(new IOException("disk full")));

        var model = new SettingsModel<ISettingsDataRepository>(
            new TestDataLocationProvider(),
            failingRepo.Object,
            ownedResource: owned.Object);
        _ = model.GetData<TestSettingsData>();

        await Assert.ThrowsAsync<IOException>(() => model.RequestSaveAsync()).ConfigureAwait(false);
        await Assert.ThrowsAsync<IOException>(() => model.DisposeAsync().AsTask()).ConfigureAwait(false);
        owned.Verify(resource => resource.Dispose(), Times.Never);

        model.DiscardPending();
        await model.DisposeAsync().ConfigureAwait(false);
        owned.Verify(resource => resource.Dispose(), Times.Once);

        // 验证在途失败期间调用 DiscardPending 后再发起新保存：旧失败不覆盖新脏态。
        var firstGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var saveCount = 0;
        var stagedRepo = new Mock<ISettingsDataRepository>();
        stagedRepo
            .Setup(r => r.SaveAllAsync(It.IsAny<IEnumerable<(IDataLocation location, IData data)>>(), It.IsAny<CancellationToken>()))
            .Returns(() => ++saveCount == 1 ? firstGate.Task : Task.CompletedTask);

        var secondModel = new SettingsModel<ISettingsDataRepository>(
            new TestDataLocationProvider(),
            stagedRepo.Object);
        _ = secondModel.GetData<TestSettingsData>();

        var inFlight = secondModel.RequestSaveAsync();
        secondModel.DiscardPending();
        _ = secondModel.RequestSaveAsync();
        firstGate.SetException(new IOException("first batch failed"));

        await Assert.ThrowsAsync<IOException>(() => inFlight).ConfigureAwait(false);
        await secondModel.DisposeAsync().ConfigureAwait(false);
        Assert.That(saveCount, Is.EqualTo(2));
    }

    /// <summary>A failed section load cannot commit an otherwise valid section early.</summary>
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
        repository.Stored["TestLatestSettingsData"] = new TestSettingsData { Value = "wrong-type", Version = 1 };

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
    ///     验证未实现 <see cref="ICloneable" /> 的应用器设置数据（无论是否有公开无参构造函数）
    ///     经 <see cref="SettingsSystem.ApplyAllAsync" /> 仍可正常应用，
    ///     但 <see cref="SettingsModel{TRepository}.SaveAllAsync" /> 在零反射模式下会抛出 <see cref="NotSupportedException" />。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataLacksICloneable_ShouldThrowNotSupportedExceptionBeforeRepository()
    {
        var paramOnlyRepo = new FailOnSaveRepository();
        var paramNotifications = new List<object>();
        var paramOnlyModel = new SettingsModel<FailOnSaveRepository>(
            new TestDataLocationProvider(),
            paramOnlyRepo,
            publishEvent: paramNotifications.Add);
        var paramSystem = new SettingsSystem(paramOnlyModel, paramNotifications.Add);
        paramOnlyModel.RegisterApplicator(new ParameterizedOnlyApplicator(new ParameterizedOnlySettingsData("tag")));

        await paramSystem.ApplyAllAsync().ConfigureAwait(false);
        var paramEx = await Assert.CatchAsync<NotSupportedException>(() => paramOnlyModel.SaveAllAsync()).ConfigureAwait(false);

        var privateCtorRepo = new FailOnSaveRepository();
        var privateCtorModel = new SettingsModel<FailOnSaveRepository>(
            new TestDataLocationProvider(),
            privateCtorRepo);
        privateCtorModel.RegisterApplicator(new PrivateCtorOnlyApplicator(new PrivateCtorOnlySettingsData("tag")));

        var privateEx = await Assert.CatchAsync<NotSupportedException>(() => privateCtorModel.SaveAllAsync()).ConfigureAwait(false);

        var valueTypeRepo = new FailOnSaveRepository();
        var valueTypeModel = new SettingsModel<FailOnSaveRepository>(
            new TestDataLocationProvider(),
            valueTypeRepo);
        valueTypeModel.RegisterApplicator(new ValueTypeSettingsApplicator("v1-struct"));
        var valueEx = await Assert.CatchAsync<NotSupportedException>(() => valueTypeModel.SaveAllAsync()).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(paramEx, Is.Not.Null);
            Assert.That(paramNotifications.OfType<SettingsSavedAllEvent>(), Is.Empty);
            Assert.That(privateEx, Is.Not.Null);
            Assert.That(valueEx, Is.Not.Null);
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

    /// <summary>验证应用器注册、查询、SaveAllAsync、SettingsSystem.ApplyAllAsync、Reset 与 ResetAll 的完整生命周期事件。</summary>
    [Test]
    public async Task ApplicatorLifecycle_SaveApplyAndReset_ShouldNotifyAndMutateState()
    {
        var repository = new FakeSettingsDataRepository();
        var notifications = new List<object>();
        var model = new SettingsModel<FakeSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            publishEvent: notifications.Add);
        var system = new SettingsSystem(model, notifications.Add);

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
        await system.ApplyAllAsync().ConfigureAwait(false);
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

    /// <summary>验证 SettingsSystem.ApplyAllAsync 在应用器失败时汇总 AggregateException 并不发布成功事件。</summary>
    [Test]
    public async Task ApplyAllAsync_WhenApplicatorFails_ThrowsAggregateExceptionWithoutNotification()
    {
        var notifications = new List<object>();
        var model = new SettingsModel<FakeSettingsDataRepository>(
            new TestDataLocationProvider(),
            new FakeSettingsDataRepository(),
            publishEvent: notifications.Add);
        var system = new SettingsSystem(model, notifications.Add);
        model.RegisterApplicator(new FailingApplicator());

        var ex = await Assert.CatchAsync<AggregateException>(() => system.ApplyAllAsync()).ConfigureAwait(false);

        Assert.That(ex!.InnerExceptions, Has.Count.EqualTo(1));
        Assert.That(notifications.OfType<SettingsAppliedAllEvent>(), Is.Empty);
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

    /// <summary>
    ///     验证所有 5 个内置设置数据类型经由零反射源生成 <see cref="GFramework.Game.Serializer.JsonSerializer" /> 序列化与反序列化后，
    ///     具有公开 setter 的 <c>Version</c> 与 <c>LastModified</c> 均完整保留。
    /// </summary>
    [Test]
    public void BuiltInSettings_JsonSerializer_ShouldRoundTripVersionAndLastModified()
    {
        var serializer = GameTestsJsonContext.CreateSerializer();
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
    ///     验证使用真实 <see cref="GFramework.Game.Serializer.JsonSerializer" /> 与 UTF-8
    ///     <see cref="UnifiedSettingsDataRepository" /> + <see cref="SaveMigrationGraph" /> 时，
    ///     旧版文档会经由迁移图升级到目标版本。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SettingsModel_WithRealJsonSerializer_ShouldMigrateViaSaveMigrationGraph()
    {
        var serializer = GameTestsJsonContext.CreateSerializer();
        var locationProvider = new DefaultSettingsLocationProvider();
        var migrated = false;
        var migrationGraph = new SaveMigrationGraph(
        [
            new SaveMigrationStep(
                1,
                2,
                "Scale master volume to v2 range",
                (block, _) =>
                {
                    migrated = true;
                    var next = block.Clone();
                    next.Version = 2;
                    if (next.Data["sections"]?["audio"] is System.Text.Json.Nodes.JsonObject audioNode)
                    {
                        var oldVolume = audioNode["MasterVolume"]?.GetValue<float>() ?? 0.4f;
                        audioNode["MasterVolume"] = oldVolume * 2.0f;
                    }

                    return Task.FromResult(next);
                }),
        ]);

        var legacyStorage = new InMemoryStorage(serializer);
        const string legacyUnifiedJson =
            """{"version":1,"sections":{"audio":{"MasterVolume":0.4,"Version":1,"LastModified":"2024-06-15T12:34:56Z"}}}""";
        await legacyStorage.WriteSnapshotAsync(
            "user://settings.json",
            new StorageSnapshot(Encoding.UTF8.GetBytes(legacyUnifiedJson))).ConfigureAwait(false);

        using var legacyRepository = new UnifiedSettingsDataRepository(
            legacyStorage,
            serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false },
            "user://settings.json",
            migrationGraph: migrationGraph,
            targetVersion: 2);
        var legacyModel = new SettingsModel<UnifiedSettingsDataRepository>(locationProvider, legacyRepository);
        var legacyAudio = legacyModel.GetData<AudioSettings>();

        await legacyModel.InitializeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(migrated, Is.True);
            Assert.That(legacyAudio.MasterVolume, Is.EqualTo(0.8f).Within(0.0001f));
        });
    }

    /// <summary>
    ///     验证高于当前目标版本的统一设置文档会被拒绝并保留当前默认值。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SettingsModel_WithRealJsonSerializer_ShouldRejectNewerDocumentVersion()
    {
        var serializer = GameTestsJsonContext.CreateSerializer();
        var locationProvider = new DefaultSettingsLocationProvider();
        var newerStorage = new InMemoryStorage(serializer);
        const string newerUnifiedJson =
            """{"version":99,"sections":{"audio":{"MasterVolume":0.2,"Version":1,"LastModified":"2024-06-15T12:34:56Z"}}}""";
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
            Assert.That(newerAudio.MasterVolume, Is.EqualTo(1.0f));
        });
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

    private sealed class TestSettingsData : ISettingsData, ICloneable
    {
        /// <summary>获取或设置测试设置文本值。</summary>
        public string Value { get; set; } = "default";

        /// <inheritdoc />
        public int Version { get; set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; private set; } = DateTime.UtcNow;

        /// <summary>当作为快照源对象被复制时触发的观测回调。</summary>
        public Action? OnSnapshotCopied
        {
            get; set;
        }

        /// <summary>当本实例通过 <see cref="LoadFrom" /> 接收加载数据时触发的观测回调。</summary>
        public Action? OnLoaded
        {
            get; set;
        }

        /// <inheritdoc />
        public object Clone()
        {
            OnSnapshotCopied?.Invoke();
            return new TestSettingsData
            {
                Value = Value,
                Version = Version,
                LastModified = LastModified,
            };
        }

        /// <inheritdoc />
        public void Reset()
        {
            Value = "default";
            Version = 1;
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not TestSettingsData data)
            {
                return;
            }

            OnLoaded?.Invoke();
            data.OnSnapshotCopied?.Invoke();
            Value = data.Value;
            Version = data.Version;
            LastModified = data.LastModified;
        }
    }

    private sealed class TestLatestSettingsData : ISettingsData
    {
        /// <summary>获取或设置最新版本测试设置文本值。</summary>
        public string Value { get; set; } = "default-v3";

        /// <inheritdoc />
        public int Version { get; set; } = 3;

        /// <inheritdoc />
        public DateTime LastModified { get; private set; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
            Value = "default-v3";
            Version = 3;
        }

        /// <inheritdoc />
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

        /// <summary>获取累计保存调用次数。</summary>
        public int SaveCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public async Task SaveAllAsync(
            IEnumerable<(IDataLocation location, IData data)> dataList,
            CancellationToken cancellationToken = default)
        {
            SaveCount++;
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

        /// <inheritdoc />
        public Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default) where T : class, IData, new()
        {
            return Task.FromResult(Stored.TryGetValue(location.Key, out var data) ? (T)data : new T());
        }

        /// <inheritdoc />
        public Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default) where T : class, IData
        {
            Stored[location.Key] = data;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Stored.ContainsKey(location.Key));
        }

        /// <inheritdoc />
        public Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default)
        {
            Stored.Remove(location.Key);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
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

        /// <inheritdoc />
        public void RegisterDataType(IDataLocation location, Type type)
        {
            RegisteredTypes[location.Key] = type;
        }
    }

    private sealed class TestDataLocationProvider : IDataLocationProvider
    {
        /// <inheritdoc />
        public IDataLocation GetLocation(Type type)
        {
            return new TestDataLocation(type.Name);
        }
    }

    private sealed class TestDataLocation(string key) : IDataLocation
    {
        /// <inheritdoc />
        public string Key { get; } = key;

        /// <inheritdoc />
        public StorageKinds Kinds => StorageKinds.Memory;

        /// <inheritdoc />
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

    /// <summary>未重写 <see cref="AudioSettings.Clone" /> 的内置设置派生类，用于回归验证快照克隆回退路径。</summary>
    private sealed class CustomAudioSettings : AudioSettings
    {
        /// <summary>获取或设置语音音量。</summary>
        public float VoiceVolume { get; set; } = 0.8f;

        /// <inheritdoc />
        public override void Reset()
        {
            base.Reset();
            VoiceVolume = 0.8f;
        }

        /// <inheritdoc />
        public override void LoadFrom(ISettingsData source)
        {
            base.LoadFrom(source);
            if (source is CustomAudioSettings other)
            {
                VoiceVolume = other.VoiceVolume;
            }
        }
    }
}
