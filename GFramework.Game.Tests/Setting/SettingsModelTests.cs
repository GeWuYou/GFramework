// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using System.Threading;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Enums;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Setting;
using GFramework.Game.Setting.Events;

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

        var saveTask = model.SaveAllAsync();
        await repository.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        // 在异步仓储真正落盘前继续修改实时设置实例，已进入保存队列的快照必须保持旧值。
        live.Value = "v2-mutated-during-save";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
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
        model.RegisterApplicator(applicator);

        var saveTask = model.SaveAllAsync();
        await repository.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        applicator.SettingsData.Value = "v2-mutated-during-save";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (TestSettingsData)repository.Captured[nameof(TestSettingsData)];
            Assert.That(saved, Is.Not.SameAs(applicator.SettingsData));
            Assert.That(saved.Value, Is.EqualTo("v1-before-save"));
            Assert.That(saved.LastModified, Is.EqualTo(originalTimestamp));
            Assert.That(applicator.SettingsData.Value, Is.EqualTo("v2-mutated-during-save"));
        });
    }

    /// <summary>
    ///     验证仅通过 <see cref="SettingsModel{TRepository}.RegisterApplicator{T}" /> 注册且没有无参构造函数的设置数据
    ///     也能在宿主线程上脱离实时对象捕获快照。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenRegisteredOnlyViaApplicatorWithoutParameterlessConstructor_ShouldCaptureDetachedSnapshot()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var live = new NonDefaultCtorSettingsData("custom-tag")
        {
            Value = "v1-before-save",
        };
        var originalTimestamp = live.LastModified;
        model.RegisterApplicator(new NonDefaultCtorApplicator(live));

        var saveTask = model.SaveAllAsync();
        await repository.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        live.Value = "v2-mutated-during-save";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (NonDefaultCtorSettingsData)repository.Captured[nameof(NonDefaultCtorSettingsData)];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.Tag, Is.EqualTo("custom-tag"));
            Assert.That(saved.Value, Is.EqualTo("v1-before-save"));
            Assert.That(saved.LastModified, Is.EqualTo(originalTimestamp));
            Assert.That(live.Value, Is.EqualTo("v2-mutated-during-save"));
        });
    }

    /// <summary>
    ///     验证仅通过应用器注册且带私有无参构造函数的设置数据，在保存快照时不会退化为 <c>new + LoadFrom</c>
    ///     而丢失构造期只读字段与原始时间戳。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataHasPrivateParameterlessCtor_ShouldPreserveReadOnlyCtorFieldsAndLastModified()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var live = new PrivateCtorSettingsData("custom-tag")
        {
            Value = "v1-before-save",
        };
        var originalTimestamp = live.LastModified;
        model.RegisterApplicator(new PrivateCtorApplicator(live));

        await Task.Delay(25).ConfigureAwait(false);
        var saveTask = model.SaveAllAsync();
        await repository.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        live.Value = "v2-mutated-during-save";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (PrivateCtorSettingsData)repository.Captured[nameof(PrivateCtorSettingsData)];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.Tag, Is.EqualTo("custom-tag"));
            Assert.That(saved.Value, Is.EqualTo("v1-before-save"));
            Assert.That(saved.LastModified, Is.EqualTo(originalTimestamp));
            Assert.That(live.Value, Is.EqualTo("v2-mutated-during-save"));
        });
    }

    /// <summary>
    ///     验证仅通过应用器注册且持有可变集合成员的设置数据，在仓储等待期间修改实时集合不会污染待保存快照。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataHasMutableReferenceCollection_ShouldDeepIsolateSnapshot()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var live = new MutableCollectionSettingsData("custom-tag", ["v1-initial"]);
        model.RegisterApplicator(new MutableCollectionApplicator(live));

        var saveTask = model.SaveAllAsync();
        await repository.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        live.Tags.Add("v2-mutated-during-save");
        live.Metadata["mode"] = "mutated";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (MutableCollectionSettingsData)repository.Captured[nameof(MutableCollectionSettingsData)];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.Tag, Is.EqualTo("custom-tag"));
            Assert.That(saved.Tags, Is.Not.SameAs(live.Tags));
            Assert.That(saved.Tags, Is.EqualTo((string[])["v1-initial"]));
            Assert.That(saved.Metadata, Is.Not.SameAs(live.Metadata));
            Assert.That(saved.Metadata["mode"], Is.EqualTo("initial"));
            Assert.That(live.Tags, Is.EqualTo((string[])["v1-initial", "v2-mutated-during-save"]));
            Assert.That(live.Metadata["mode"], Is.EqualTo("mutated"));
        });
    }

    /// <summary>
    ///     验证仅通过应用器注册且包含引用标识键 <see cref="Dictionary{TKey, TValue}" /> 与 <see cref="HashSet{T}" /> 的设置数据，
    ///     在深拷贝快照后可通过克隆后的引用键正常命中查找，且与实时集合彻底隔离。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataHasReferenceKeyHashedCollections_ShouldPreserveLookupInSnapshot()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var liveKey = new ReferenceKey("v1-label");
        var live = new ReferenceKeyCollectionSettingsData(liveKey);
        model.RegisterApplicator(new ReferenceKeyCollectionApplicator(live));

        var saveTask = model.SaveAllAsync();
        await repository.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        liveKey.Label = "v2-mutated-label";
        live.KeyedValues[liveKey] = "v2-mutated-value";
        live.ActiveKeys.Clear();
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (ReferenceKeyCollectionSettingsData)repository.Captured[nameof(ReferenceKeyCollectionSettingsData)];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.PrimaryKey, Is.Not.SameAs(liveKey));
            Assert.That(saved.PrimaryKey.Label, Is.EqualTo("v1-label"));
            Assert.That(saved.KeyedValues.TryGetValue(saved.PrimaryKey, out var value), Is.True);
            Assert.That(value, Is.EqualTo("v1-value"));
            Assert.That(saved.KeyedValues.ContainsKey(liveKey), Is.False);
            Assert.That(saved.ActiveKeys.Contains(saved.PrimaryKey), Is.True);
            Assert.That(saved.ActiveKeys.Contains(liveKey), Is.False);
        });
    }

    /// <summary>
    ///     验证仅通过应用器注册且包含自引用装箱结构体的设置数据，在深拷贝快照时能够安全断开循环引用并保留独立副本。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataContainsSelfReferentialBoxedStruct_ShouldBreakCycleAndCloneSnapshot()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        ISelfReferentialBoxedNode liveBox = new SelfReferentialBoxedStruct("v1-box");
        liveBox.Self = liveBox;
        var live = new SelfReferentialBoxedSettingsData(liveBox);
        model.RegisterApplicator(new SelfReferentialBoxedApplicator(live));

        var saveTask = model.SaveAllAsync();
        await repository.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        liveBox.Label = "v2-mutated-box";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (SelfReferentialBoxedSettingsData)repository.Captured[nameof(SelfReferentialBoxedSettingsData)];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.BoxedNode, Is.Not.SameAs(liveBox));
            Assert.That(saved.BoxedNode.Self, Is.SameAs(saved.BoxedNode));
            Assert.That(saved.BoxedNode.Label, Is.EqualTo("v1-box"));
            Assert.That(liveBox.Label, Is.EqualTo("v2-mutated-box"));
        });
    }

    /// <summary>
    ///     验证仅通过应用器注册且包含派生自 <see cref="Dictionary{TKey, TValue}" /> 的引用键映射时，
    ///     快照同时保留派生类型、构造期只读字段、深拷贝派生可变字段以及重建后的引用键查找能力，且不破坏实时字典。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataHasDerivedReferenceKeyDictionary_ShouldPreserveTypeFieldsAndLookup()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var liveKey = new ReferenceKey("v1-label");
        var live = new DerivedDictionarySettingsData("derived-tag", liveKey);
        model.RegisterApplicator(new DerivedDictionaryApplicator(live));

        var saveTask = model.SaveAllAsync();
        await repository.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        liveKey.Label = "v2-mutated-label";
        live.Map.Notes.Add("v2-mutated-note");
        live.Map[liveKey] = "v2-mutated-value";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (DerivedDictionarySettingsData)repository.Captured[nameof(DerivedDictionarySettingsData)];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.Map, Is.InstanceOf<DerivedReferenceKeyMap>());
            Assert.That(saved.Map, Is.Not.SameAs(live.Map));
            Assert.That(saved.Map.Tag, Is.EqualTo("derived-tag"));
            Assert.That(saved.Map.Notes, Is.Not.SameAs(live.Map.Notes));
            Assert.That(saved.Map.Notes, Is.EqualTo((string[])["v1-note"]));
            Assert.That(saved.PrimaryKey, Is.Not.SameAs(liveKey));
            Assert.That(saved.PrimaryKey.Label, Is.EqualTo("v1-label"));
            Assert.That(saved.Map.TryGetValue(saved.PrimaryKey, out var value), Is.True);
            Assert.That(value, Is.EqualTo("v1-value"));
            Assert.That(saved.Map.ContainsKey(liveKey), Is.False);
            Assert.That(live.Map.TryGetValue(liveKey, out var liveValue), Is.True);
            Assert.That(liveValue, Is.EqualTo("v2-mutated-value"));
            Assert.That(live.Map.Notes, Is.EqualTo((string[])["v1-note", "v2-mutated-note"]));
        });
    }

    /// <summary>
    ///     验证仅含字符串/值字段的可变装箱结构体通过接口保存时，深拷贝快照会创建新的装箱副本并登记 <c>visited</c>，
    ///     防止仓储等待期间的实时修改泄漏到快照，同时保留快照内部引用别名与普通结构体字段的值复制行为。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataContainsMutableBoxedStringStruct_ShouldCloneBoxAndIsolateMutations()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        IMutableLabelBox liveBox = new MutableLabelStruct("v1-box");
        var live = new MutableBoxedLabelSettingsData(liveBox, new MutableLabelStruct("v1-inline"));
        model.RegisterApplicator(new MutableBoxedLabelApplicator(live));

        var saveTask = model.SaveAllAsync();
        await repository.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        liveBox.Label = "v2-mutated-box";
        live.InlineBox = new MutableLabelStruct("v2-mutated-inline");
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (MutableBoxedLabelSettingsData)repository.Captured[nameof(MutableBoxedLabelSettingsData)];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.PrimaryBox, Is.Not.SameAs(liveBox));
            Assert.That(saved.AliasBox, Is.SameAs(saved.PrimaryBox));
            Assert.That(saved.PrimaryBox.Label, Is.EqualTo("v1-box"));
            Assert.That(saved.InlineBox.Label, Is.EqualTo("v1-inline"));
            Assert.That(liveBox.Label, Is.EqualTo("v2-mutated-box"));
        });
    }

    /// <summary>
    ///     验证自定义比较器引用设置图内对象时，精准字典、派生字典、哈希集合与并发字典克隆均会以同一 <c>visited</c>
    ///     映射克隆比较器并保持源集合的键等价关系，同时保留内置字符串比较器的原有语义。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataUsesGraphReferencingComparers_ShouldPreserveKeyEquivalenceAcrossCollections()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var anchorKey = new AnchoredKey(1, "p-v1");
        var otherKey = new AnchoredKey(1, "q-v1");
        var comparer = new AnchorAwareKeyComparer(anchorKey);
        var live = new GraphComparerSettingsData(anchorKey, otherKey, comparer);
        model.RegisterApplicator(new GraphComparerApplicator(live));

        var saveTask = model.SaveAllAsync();
        await repository.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        anchorKey.Label = "p-v2";
        otherKey.Label = "q-v2";
        live.ExactMap.Clear();
        live.DerivedMap.Clear();
        live.ActiveSet.Clear();
        live.ConcurrentMap.Clear();
        live.CaseInsensitiveMap["mode"] = "mutated";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (GraphComparerSettingsData)repository.Captured[nameof(GraphComparerSettingsData)];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.AnchorKey, Is.Not.SameAs(anchorKey));
            Assert.That(saved.OtherKey, Is.Not.SameAs(otherKey));
            Assert.That(saved.AnchorKey.Label, Is.EqualTo("p-v1"));
            Assert.That(saved.OtherKey.Label, Is.EqualTo("q-v1"));
            AssertGraphComparerCollections(saved, comparer);
        });
    }

    /// <summary>校验带图内引用比较器的四类集合与内置字符串比较器在快照中的等价关系与实例复用。</summary>
    /// <param name="saved">捕获到的设置数据快照。</param>
    /// <param name="liveComparer">实时集合使用的原始自定义比较器。</param>
    private static void AssertGraphComparerCollections(
        GraphComparerSettingsData saved,
        AnchorAwareKeyComparer liveComparer)
    {
        Assert.That(saved.ExactMap.Comparer, Is.Not.SameAs(liveComparer));
        var clonedComparer = saved.ExactMap.Comparer as AnchorAwareKeyComparer;
        Assert.That(clonedComparer, Is.Not.Null);
        Assert.That(clonedComparer!.Anchor, Is.SameAs(saved.AnchorKey));

        AssertAnchoredDictionary(saved.ExactMap, saved.AnchorKey, saved.OtherKey);
        Assert.That(saved.DerivedMap, Is.InstanceOf<DerivedAnchoredKeyMap>());
        Assert.That(saved.DerivedMap.Comparer, Is.SameAs(clonedComparer));
        AssertAnchoredDictionary(saved.DerivedMap, saved.AnchorKey, saved.OtherKey);

        Assert.That(saved.ActiveSet.Count, Is.EqualTo(2));
        Assert.That(saved.ActiveSet.Comparer, Is.SameAs(clonedComparer));
        Assert.That(saved.ActiveSet.Contains(saved.AnchorKey), Is.True);
        Assert.That(saved.ActiveSet.Contains(saved.OtherKey), Is.True);

        Assert.That(saved.ConcurrentMap.Comparer, Is.SameAs(clonedComparer));
        AssertAnchoredDictionary(saved.ConcurrentMap, saved.AnchorKey, saved.OtherKey);

        Assert.That(saved.CaseInsensitiveMap.Comparer, Is.SameAs(StringComparer.OrdinalIgnoreCase));
        Assert.That(saved.CaseInsensitiveMap.TryGetValue("MODE", out var modeVal), Is.True);
        Assert.That(modeVal, Is.EqualTo("initial"));
    }

    /// <summary>校验字典快照完整保留了锚点键与非锚点键两条记录。</summary>
    /// <param name="map">待校验的字典快照。</param>
    /// <param name="anchorKey">克隆后的锚点键。</param>
    /// <param name="otherKey">克隆后的非锚点键。</param>
    private static void AssertAnchoredDictionary(
        IReadOnlyDictionary<AnchoredKey, string> map,
        AnchoredKey anchorKey,
        AnchoredKey otherKey)
    {
        Assert.That(map.Count, Is.EqualTo(2));
        Assert.That(map.TryGetValue(anchorKey, out var anchorVal), Is.True);
        Assert.That(anchorVal, Is.EqualTo("anchor-value"));
        Assert.That(map.TryGetValue(otherKey, out var otherVal), Is.True);
        Assert.That(otherVal, Is.EqualTo("other-value"));
    }

    /// <summary>
    ///     验证派生自定义比较器的字段持有使用自身作为比较器的字典、哈希集合与并发字典（循环引用），
    ///     且基类声明的锚点字段晚于派生集合字段被遍历时，快照仍会在全图字段克隆完成后再重建哈希条目，
    ///     使锚点键与非锚点键均可被准确查找到且与实时对象隔离。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenCyclicDerivedComparerReferencesOwnCollections_ShouldDeferRehashUntilFieldsCloned()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var anchorKey = new AnchoredKey(1, "p-v1");
        var otherKey = new AnchoredKey(1, "q-v1");
        var liveComparer = new DerivedCyclicAnchorComparer(anchorKey, otherKey);
        var live = new CyclicComparerSettingsData(liveComparer, anchorKey, otherKey);
        model.RegisterApplicator(new CyclicComparerApplicator(live));

        var saveTask = model.SaveAllAsync();
        await WaitForRepositoryStartAsync(saveTask, repository).ConfigureAwait(false);

        anchorKey.Label = "p-v2";
        otherKey.Label = "q-v2";
        liveComparer.Cache.Clear();
        liveComparer.Seen.Clear();
        liveComparer.ConcurrentCache.Clear();
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (CyclicComparerSettingsData)repository.Captured[nameof(CyclicComparerSettingsData)];
            AssertCyclicComparerSnapshot(saved, live, liveComparer, anchorKey, otherKey);
        });
    }

    /// <summary>
    ///     验证当字典 <c>A</c> 存放在字典 <c>B</c> 的值中且 <c>A</c> 的自定义比较器依赖 <c>B</c> 已填充时，
    ///     快照克隆会先填充被比较器依赖的字典 <c>B</c>，再重建 <c>A</c> 的哈希条目，避免同哈希键发生覆盖丢数据。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenComparerDependsOnAnotherDictionaryContent_ShouldPopulateDependencyFirst()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var key1 = new AnchoredKey(1, "k1-v1");
        var key2 = new AnchoredKey(2, "k2-v1");
        var live = new DependentDictionarySettingsData(key1, key2);
        model.RegisterApplicator(new DependentDictionaryApplicator(live));

        var saveTask = model.SaveAllAsync();
        await WaitForRepositoryStartAsync(saveTask, repository).ConfigureAwait(false);

        live.Container.Clear();
        live.Dependent.Clear();
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (DependentDictionarySettingsData)repository.Captured[nameof(DependentDictionarySettingsData)];
            Assert.That(saved, Is.Not.SameAs(live));
            Assert.That(saved.Container.Count, Is.EqualTo(2));
            Assert.That(saved.Dependent.Count, Is.EqualTo(2));
            Assert.That(saved.Container["nested"], Is.SameAs(saved.Dependent));
            Assert.That(saved.Dependent.TryGetValue(saved.Key1, out var val1), Is.True);
            Assert.That(val1, Is.EqualTo("a1"));
            Assert.That(saved.Dependent.TryGetValue(saved.Key2, out var val2), Is.True);
            Assert.That(val2, Is.EqualTo("a2"));
        });
    }

    /// <summary>
    ///     验证当两个哈希集合的比较器彼此强依赖对方先填充且形成不可满足的内容循环时，
    ///     快照克隆会在调用仓储前抛出异常，而不是静默提交丢失条目的快照。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenMutualComparerContentDependencyCannotBeSatisfied_ShouldThrowBeforeRepository()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var live = new MutualDependentDictionariesSettingsData();
        model.RegisterApplicator(new MutualDependentDictionariesApplicator(live));

        var ex = await Assert.CatchAsync<InvalidOperationException>(() => model.SaveAllAsync()).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(ex, Is.Not.Null);
            Assert.That(repository.Started.Task.IsCompleted, Is.False);
            Assert.That(repository.Captured, Is.Empty);
        });
    }

    /// <summary>
    ///     验证上界为 <see cref="int.MaxValue" /> 的非零下界一维与二维数组在克隆时不会发生索引自增溢出，
    ///     且保留原有下界与元素深拷贝隔离。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataHasNonZeroUpperBoundMaxValueArrays_ShouldCloneWithoutOverflow()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var liveOneDKey = new ReferenceKey("1d-v1");
        var liveTwoDKey = new ReferenceKey("2d-v1");
        var live = new MaxBoundArraySettingsData(liveOneDKey, liveTwoDKey);
        model.RegisterApplicator(new MaxBoundArrayApplicator(live));

        var saveTask = model.SaveAllAsync();
        await WaitForRepositoryStartAsync(saveTask, repository).ConfigureAwait(false);

        liveOneDKey.Label = "1d-v2";
        liveTwoDKey.Label = "2d-v2";
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (MaxBoundArraySettingsData)repository.Captured[nameof(MaxBoundArraySettingsData)];
            Assert.That(saved.OneDimensional.GetLowerBound(0), Is.EqualTo(int.MaxValue));
            var savedOneDKey = (ReferenceKey)saved.OneDimensional.GetValue(int.MaxValue)!;
            Assert.That(savedOneDKey, Is.Not.SameAs(liveOneDKey));
            Assert.That(savedOneDKey.Label, Is.EqualTo("1d-v1"));

            Assert.That(saved.TwoDimensional.GetLowerBound(0), Is.EqualTo(int.MaxValue));
            Assert.That(saved.TwoDimensional.GetLowerBound(1), Is.EqualTo(int.MaxValue));
            var savedTwoDKey = (ReferenceKey)saved.TwoDimensional.GetValue(int.MaxValue, int.MaxValue)!;
            Assert.That(savedTwoDKey, Is.Not.SameAs(liveTwoDKey));
            Assert.That(savedTwoDKey.Label, Is.EqualTo("2d-v1"));
        });
    }

    /// <summary>
    ///     验证自定义可变 <see cref="StringComparer" /> 子类会通过克隆上下文创建独立副本以隔离后续状态修改，
    ///     同时内置 <see cref="StringComparer.OrdinalIgnoreCase" /> 仍保持原实例复用。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task SaveAllAsync_WhenApplicatorDataUsesCustomMutableStringComparer_ShouldCloneComparerAndIsolateMutations()
    {
        var repository = new GatedSettingsDataRepository();
        var dispatcher = new RecordingDispatcher();
        var model = new SettingsModel<GatedSettingsDataRepository>(
            new TestDataLocationProvider(),
            repository,
            dispatcher: dispatcher);
        var liveComparer = new MutableCaseStringComparer(ignoreCase: true);
        var live = new CustomStringComparerSettingsData(liveComparer);
        model.RegisterApplicator(new CustomStringComparerApplicator(live));

        var saveTask = model.SaveAllAsync();
        await WaitForRepositoryStartAsync(saveTask, repository).ConfigureAwait(false);

        liveComparer.IgnoreCase = false;
        repository.Release.TrySetResult();
        await saveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.InvokeCount, Is.EqualTo(1));
            var saved = (CustomStringComparerSettingsData)repository.Captured[nameof(CustomStringComparerSettingsData)];
            Assert.That(saved.CustomMap.Comparer, Is.Not.SameAs(liveComparer));
            Assert.That(saved.CustomMap.TryGetValue("MODE", out var savedValue), Is.True);
            Assert.That(savedValue, Is.EqualTo("initial"));
            Assert.That(live.CustomMap.ContainsKey("MODE"), Is.False);
            Assert.That(saved.BuiltInMap.Comparer, Is.SameAs(StringComparer.OrdinalIgnoreCase));
            Assert.That(saved.BuiltInMap.TryGetValue("MODE", out var builtInValue), Is.True);
            Assert.That(builtInValue, Is.EqualTo("initial"));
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

    /// <summary>校验循环派生比较器及其内部三类哈希集合快照的引用隔离与键查找完整性。</summary>
    /// <param name="saved">捕获到的设置数据快照。</param>
    /// <param name="live">实时设置数据实例。</param>
    /// <param name="liveComparer">实时派生比较器实例。</param>
    /// <param name="liveAnchor">实时锚点键实例。</param>
    /// <param name="liveOther">实时非锚点键实例。</param>
    private static void AssertCyclicComparerSnapshot(
        CyclicComparerSettingsData saved,
        CyclicComparerSettingsData live,
        DerivedCyclicAnchorComparer liveComparer,
        AnchoredKey liveAnchor,
        AnchoredKey liveOther)
    {
        Assert.That(saved, Is.Not.SameAs(live));
        Assert.That(saved.Comparer, Is.Not.SameAs(liveComparer));
        Assert.That(saved.AnchorKey, Is.Not.SameAs(liveAnchor));
        Assert.That(saved.OtherKey, Is.Not.SameAs(liveOther));
        Assert.That(saved.AnchorKey.Label, Is.EqualTo("p-v1"));
        Assert.That(saved.OtherKey.Label, Is.EqualTo("q-v1"));
        Assert.That(saved.Comparer.Anchor, Is.SameAs(saved.AnchorKey));

        Assert.That(saved.Comparer.Cache.Comparer, Is.SameAs(saved.Comparer));
        AssertAnchoredDictionary(saved.Comparer.Cache, saved.AnchorKey, saved.OtherKey);

        Assert.That(saved.Comparer.Seen.Comparer, Is.SameAs(saved.Comparer));
        Assert.That(saved.Comparer.Seen.Count, Is.EqualTo(2));
        Assert.That(saved.Comparer.Seen.Contains(saved.AnchorKey), Is.True);
        Assert.That(saved.Comparer.Seen.Contains(saved.OtherKey), Is.True);

        Assert.That(saved.Comparer.ConcurrentCache.Comparer, Is.SameAs(saved.Comparer));
        AssertAnchoredDictionary(saved.Comparer.ConcurrentCache, saved.AnchorKey, saved.OtherKey);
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

    private sealed class TestSettingsData : ISettingsData
    {
        public string Value { get; set; } = "default";

        public int Version { get; set; } = 1;

        public DateTime LastModified { get; private set; } = DateTime.UtcNow;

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

    /// <summary>记录调度调用次数的内联调度器。</summary>
    private sealed class RecordingDispatcher : IGameDispatcher
    {
        /// <summary>获取调度执行次数。</summary>
        public int InvokeCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            InvokeCount++;
            return callback();
        }
    }

    /// <summary>仅提供带参构造函数的设置数据，用于验证无默认构造时仍可脱离捕获快照。</summary>
    /// <param name="tag">构造期注入的不可变标签。</param>
    private sealed class NonDefaultCtorSettingsData(string tag) : ISettingsData
    {
        /// <summary>获取构造期注入的标签。</summary>
        public string Tag { get; } = tag;

        /// <summary>获取或设置可变测试值。</summary>
        public string Value { get; set; } = "default";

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
            if (source is not NonDefaultCtorSettingsData other)
            {
                return;
            }

            Value = other.Value;
            Version = other.Version;
            LastModified = other.LastModified;
        }
    }

    /// <summary>持有无默认构造函数设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class NonDefaultCtorApplicator(NonDefaultCtorSettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(NonDefaultCtorSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>同时包含私有无参构造函数与构造期只读字段的设置数据，其 <see cref="LoadFrom" /> 不复制 <see cref="Tag" />。</summary>
    /// <param name="tag">构造期注入的不可变标签。</param>
    private sealed class PrivateCtorSettingsData(string tag) : ISettingsData
    {
        /// <summary>模拟仅供序列化器使用的私有无参构造函数。</summary>
        private PrivateCtorSettingsData()
            : this("default")
        {
        }

        /// <summary>获取构造期注入的不可变标签。</summary>
        public string Tag { get; } = tag;

        /// <summary>获取或设置可变测试值。</summary>
        public string Value { get; set; } = "default";

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
            Value = "default";
            Version = 1;
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not PrivateCtorSettingsData other)
            {
                return;
            }

            Value = other.Value;
            Version = other.Version;
        }
    }

    /// <summary>持有私有无参构造函数设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class PrivateCtorApplicator(PrivateCtorSettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(PrivateCtorSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>包含可变列表与字典成员且无默认构造函数的测试设置数据。</summary>
    /// <param name="tag">构造期注入的标签。</param>
    /// <param name="initialTags">初始可变标签列表。</param>
    private sealed class MutableCollectionSettingsData(string tag, IEnumerable<string> initialTags) : ISettingsData
    {
        /// <summary>获取构造期注入的标签。</summary>
        public string Tag { get; } = tag;

        /// <summary>获取可变标签列表。</summary>
        public List<string> Tags { get; } = [.. initialTags];

        /// <summary>获取可变元数据字典。</summary>
        public Dictionary<string, string> Metadata
        {
            get;
        } = new(StringComparer.Ordinal)
        {
            ["mode"] = "initial",
        };

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
            Tags.Clear();
            Metadata.Clear();
            Metadata["mode"] = "initial";
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not MutableCollectionSettingsData other)
            {
                return;
            }

            Tags.Clear();
            Tags.AddRange(other.Tags);
            Metadata.Clear();
            foreach (var pair in other.Metadata)
            {
                Metadata[pair.Key] = pair.Value;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有可变集合设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class MutableCollectionApplicator(MutableCollectionSettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(MutableCollectionSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>使用默认引用相等与引用哈希码的键类型，用于验证哈希集合深拷贝后的键查找。</summary>
    /// <param name="label">键标签。</param>
    private sealed class ReferenceKey(string label)
    {
        /// <summary>获取或设置可变标签。</summary>
        public string Label { get; set; } = label;
    }

    /// <summary>持有以引用标识对象为键的字典与集合的测试设置数据。</summary>
    /// <param name="primaryKey">主键引用对象。</param>
    private sealed class ReferenceKeyCollectionSettingsData(ReferenceKey primaryKey) : ISettingsData
    {
        /// <summary>获取主键引用对象。</summary>
        public ReferenceKey PrimaryKey { get; } = primaryKey;

        /// <summary>获取以引用对象为键的字典。</summary>
        public Dictionary<ReferenceKey, string> KeyedValues
        {
            get;
        } = new()
        {
            [primaryKey] = "v1-value",
        };

        /// <summary>获取包含引用键的哈希集合。</summary>
        public HashSet<ReferenceKey> ActiveKeys { get; } = [primaryKey];

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
            KeyedValues.Clear();
            ActiveKeys.Clear();
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not ReferenceKeyCollectionSettingsData other)
            {
                return;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有引用键集合设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class ReferenceKeyCollectionApplicator(ReferenceKeyCollectionSettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(ReferenceKeyCollectionSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>用于验证装箱结构体自引用克隆的接口契约。</summary>
    private interface ISelfReferentialBoxedNode
    {
        /// <summary>获取或设置节点标签。</summary>
        string Label
        {
            get; set;
        }

        /// <summary>获取或设置指向自身装箱实例的自引用。</summary>
        object? Self
        {
            get; set;
        }
    }

    /// <summary>通过接口装箱形成堆上自引用的结构体。</summary>
    /// <param name="label">初始标签。</param>
    private struct SelfReferentialBoxedStruct(string label) : ISelfReferentialBoxedNode
    {
        /// <inheritdoc />
        public string Label { get; set; } = label;

        /// <inheritdoc />
        public object? Self
        {
            get; set;
        }
    }

    /// <summary>持有自引用装箱结构体的测试设置数据。</summary>
    /// <param name="boxedNode">已装箱的自引用节点。</param>
    private sealed class SelfReferentialBoxedSettingsData(ISelfReferentialBoxedNode boxedNode) : ISettingsData
    {
        /// <summary>获取已装箱的自引用节点。</summary>
        public ISelfReferentialBoxedNode BoxedNode { get; } = boxedNode;

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset() => BoxedNode.Label = "default";

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not SelfReferentialBoxedSettingsData other)
            {
                return;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有自引用装箱结构体设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class SelfReferentialBoxedApplicator(SelfReferentialBoxedSettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(SelfReferentialBoxedSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>派生自 <see cref="Dictionary{TKey, TValue}" /> 且携带构造期只读字段与可变集合的测试映射类型。</summary>
    /// <param name="tag">构造期注入的只读标签。</param>
    private sealed class DerivedReferenceKeyMap(string tag) : Dictionary<ReferenceKey, string>
    {
        /// <summary>获取构造期只读标签。</summary>
        public string Tag { get; } = tag;

        /// <summary>获取派生类型的可变备注列表。</summary>
        public List<string> Notes { get; } = ["v1-note"];
    }

    /// <summary>持有派生引用键字典的测试设置数据。</summary>
    private sealed class DerivedDictionarySettingsData : ISettingsData
    {
        /// <summary>使用指定标签与主键初始化派生字典设置数据。</summary>
        /// <param name="tag">派生字典只读标签。</param>
        /// <param name="primaryKey">引用主键。</param>
        public DerivedDictionarySettingsData(string tag, ReferenceKey primaryKey)
        {
            PrimaryKey = primaryKey;
            Map = new DerivedReferenceKeyMap(tag)
            {
                [primaryKey] = "v1-value",
            };
        }

        /// <summary>获取主键引用对象。</summary>
        public ReferenceKey PrimaryKey
        {
            get;
        }

        /// <summary>获取派生引用键字典。</summary>
        public DerivedReferenceKeyMap Map
        {
            get;
        }

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset() => Map.Clear();

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not DerivedDictionarySettingsData other)
            {
                return;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有派生引用键字典设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class DerivedDictionaryApplicator(DerivedDictionarySettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(DerivedDictionarySettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>用于验证仅含字符串字段的可变装箱结构体克隆契约的测试接口。</summary>
    private interface IMutableLabelBox
    {
        /// <summary>获取或设置可变标签。</summary>
        string Label
        {
            get; set;
        }
    }

    /// <summary>仅含单个字符串属性的可变结构体，用于验证通过接口装箱时的独立快照隔离。</summary>
    /// <param name="label">初始标签。</param>
    private struct MutableLabelStruct(string label) : IMutableLabelBox
    {
        /// <inheritdoc />
        public string Label { get; set; } = label;
    }

    /// <summary>同时持有接口装箱结构体别名与普通内联结构体字段的测试设置数据。</summary>
    /// <param name="boxed">已装箱的可变标签结构体。</param>
    /// <param name="inlineBox">内联值类型结构体副本。</param>
    private sealed class MutableBoxedLabelSettingsData(
        IMutableLabelBox boxed,
        MutableLabelStruct inlineBox) : ISettingsData
    {
        /// <summary>获取主装箱结构体引用。</summary>
        public IMutableLabelBox PrimaryBox { get; } = boxed;

        /// <summary>获取与主装箱结构体共享同一引用的别名。</summary>
        public IMutableLabelBox AliasBox { get; } = boxed;

        /// <summary>获取或设置内联结构体字段。</summary>
        public MutableLabelStruct InlineBox { get; set; } = inlineBox;

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset() => PrimaryBox.Label = "default";

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not MutableBoxedLabelSettingsData other)
            {
                return;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有可变装箱结构体设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class MutableBoxedLabelApplicator(MutableBoxedLabelSettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(MutableBoxedLabelSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>具有相同业务标识但可由锚点引用区分等价关系的键对象。</summary>
    /// <param name="id">业务标识。</param>
    /// <param name="label">可变标签。</param>
    private sealed class AnchoredKey(int id, string label)
    {
        /// <summary>获取业务标识。</summary>
        public int Id { get; } = id;

        /// <summary>获取或设置可变标签。</summary>
        public string Label { get; set; } = label;
    }

    /// <summary>依赖设置图内锚点对象引用的自定义比较器。</summary>
    /// <param name="anchor">用于区分键等价关系的锚点对象引用。</param>
    private sealed class AnchorAwareKeyComparer(AnchoredKey anchor) : IEqualityComparer<AnchoredKey>
    {
        /// <summary>获取比较器持有的锚点对象引用。</summary>
        public AnchoredKey Anchor { get; } = anchor;

        /// <inheritdoc />
        public bool Equals(AnchoredKey? x, AnchoredKey? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x is null || y is null)
            {
                return false;
            }

            return x.Id == y.Id && ReferenceEquals(x, Anchor) == ReferenceEquals(y, Anchor);
        }

        /// <inheritdoc />
        public int GetHashCode(AnchoredKey obj) => HashCode.Combine(obj.Id, ReferenceEquals(obj, Anchor));
    }

    /// <summary>使用自定义锚点比较器的派生字典类型。</summary>
    /// <param name="comparer">键比较器。</param>
    private sealed class DerivedAnchoredKeyMap(IEqualityComparer<AnchoredKey> comparer)
        : Dictionary<AnchoredKey, string>(comparer);

    /// <summary>同时包含多种哈希集合与图内引用比较器的测试设置数据。</summary>
    private sealed class GraphComparerSettingsData : ISettingsData
    {
        /// <summary>使用指定锚点键、普通键和比较器初始化测试设置数据。</summary>
        /// <param name="anchorKey">锚点键实例。</param>
        /// <param name="otherKey">同 <c>Id</c> 的非锚点键实例。</param>
        /// <param name="comparer">引用锚点键的自定义比较器。</param>
        public GraphComparerSettingsData(
            AnchoredKey anchorKey,
            AnchoredKey otherKey,
            AnchorAwareKeyComparer comparer)
        {
            AnchorKey = anchorKey;
            OtherKey = otherKey;
            ExactMap = new Dictionary<AnchoredKey, string>(comparer)
            {
                [anchorKey] = "anchor-value",
                [otherKey] = "other-value",
            };
            DerivedMap = new DerivedAnchoredKeyMap(comparer)
            {
                [anchorKey] = "anchor-value",
                [otherKey] = "other-value",
            };
            ActiveSet = new HashSet<AnchoredKey>(comparer)
            {
                anchorKey,
                otherKey,
            };
            ConcurrentMap = new ConcurrentDictionary<AnchoredKey, string>(comparer);
            ConcurrentMap[anchorKey] = "anchor-value";
            ConcurrentMap[otherKey] = "other-value";
            CaseInsensitiveMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["mode"] = "initial",
            };
        }

        /// <summary>获取锚点键实例。</summary>
        public AnchoredKey AnchorKey
        {
            get;
        }

        /// <summary>获取同 <c>Id</c> 的非锚点键实例。</summary>
        public AnchoredKey OtherKey
        {
            get;
        }

        /// <summary>获取精确类型字典。</summary>
        public Dictionary<AnchoredKey, string> ExactMap
        {
            get;
        }

        /// <summary>获取派生类型字典。</summary>
        public DerivedAnchoredKeyMap DerivedMap
        {
            get;
        }

        /// <summary>获取哈希集合。</summary>
        public HashSet<AnchoredKey> ActiveSet
        {
            get;
        }

        /// <summary>获取并发字典。</summary>
        public ConcurrentDictionary<AnchoredKey, string> ConcurrentMap
        {
            get;
        }

        /// <summary>获取使用内置字符串比较器的字典。</summary>
        public Dictionary<string, string> CaseInsensitiveMap
        {
            get;
        }

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
            ExactMap.Clear();
            DerivedMap.Clear();
            ActiveSet.Clear();
            ConcurrentMap.Clear();
            CaseInsensitiveMap.Clear();
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not GraphComparerSettingsData other)
            {
                return;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有图内引用比较器集合设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class GraphComparerApplicator(GraphComparerSettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(GraphComparerSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>在基类声明锚点引用字段的比较器，用于验证派生集合字段先于基类锚点字段遍历时的延迟重建行为。</summary>
    /// <param name="anchor">用于区分等价关系与哈希值的锚点对象。</param>
    private class BaseCyclicAnchorComparer(AnchoredKey anchor) : IEqualityComparer<AnchoredKey>
    {
        /// <summary>获取基类声明的锚点对象引用。</summary>
        public AnchoredKey Anchor { get; } = anchor;

        /// <inheritdoc />
        public bool Equals(AnchoredKey? x, AnchoredKey? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x is null || y is null)
            {
                return false;
            }

            return x.Id == y.Id && ReferenceEquals(x, Anchor) == ReferenceEquals(y, Anchor);
        }

        /// <inheritdoc />
        public int GetHashCode(AnchoredKey obj) => ReferenceEquals(obj, Anchor) ? 1 : 2;
    }

    /// <summary>在派生类字段中持有使用自身作为比较器的字典、哈希集合与并发字典的循环比较器。</summary>
    private sealed class DerivedCyclicAnchorComparer : BaseCyclicAnchorComparer
    {
        /// <summary>使用指定锚点键与非锚点键初始化循环比较器及其三类内部集合。</summary>
        /// <param name="anchorKey">锚点键实例。</param>
        /// <param name="otherKey">同 <c>Id</c> 的非锚点键实例。</param>
        public DerivedCyclicAnchorComparer(AnchoredKey anchorKey, AnchoredKey otherKey)
            : base(anchorKey)
        {
            Cache = new Dictionary<AnchoredKey, string>(this)
            {
                [anchorKey] = "anchor-value",
                [otherKey] = "other-value",
            };
            Seen = new HashSet<AnchoredKey>(this)
            {
                anchorKey,
                otherKey,
            };
            ConcurrentCache = new ConcurrentDictionary<AnchoredKey, string>(this);
            ConcurrentCache[anchorKey] = "anchor-value";
            ConcurrentCache[otherKey] = "other-value";
        }

        /// <summary>获取派生类声明的使用自身比较器的字典缓存。</summary>
        public Dictionary<AnchoredKey, string> Cache
        {
            get;
        }

        /// <summary>获取派生类声明的使用自身比较器的哈希集合。</summary>
        public HashSet<AnchoredKey> Seen
        {
            get;
        }

        /// <summary>获取派生类声明的使用自身比较器的并发字典缓存。</summary>
        public ConcurrentDictionary<AnchoredKey, string> ConcurrentCache
        {
            get;
        }
    }

    /// <summary>首先暴露循环派生比较器以触发派生集合先于基类锚点克隆的测试设置数据。</summary>
    /// <param name="comparer">循环派生比较器。</param>
    /// <param name="anchorKey">锚点键实例。</param>
    /// <param name="otherKey">同 <c>Id</c> 的非锚点键实例。</param>
    private sealed class CyclicComparerSettingsData(
        DerivedCyclicAnchorComparer comparer,
        AnchoredKey anchorKey,
        AnchoredKey otherKey) : ISettingsData
    {
        /// <summary>获取循环派生比较器。</summary>
        public DerivedCyclicAnchorComparer Comparer { get; } = comparer;

        /// <summary>获取锚点键实例。</summary>
        public AnchoredKey AnchorKey { get; } = anchorKey;

        /// <summary>获取非锚点键实例。</summary>
        public AnchoredKey OtherKey { get; } = otherKey;

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
            Comparer.Cache.Clear();
            Comparer.Seen.Clear();
            Comparer.ConcurrentCache.Clear();
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not CyclicComparerSettingsData other)
            {
                return;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有循环派生比较器设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class CyclicComparerApplicator(CyclicComparerSettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(CyclicComparerSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>当依赖字典为空时将所有同哈希键判为相等的自定义比较器。</summary>
    /// <param name="dependency">必须先填充的依赖字典。</param>
    private sealed class EmptyDictionaryCollidingComparer(IDictionary dependency) : IEqualityComparer<AnchoredKey>
    {
        private IDictionary _dependency = dependency;

        /// <summary>获取或设置被比较器依赖的字典实例。</summary>
        public IDictionary Dependency
        {
            get => _dependency;
            set => _dependency = value;
        }

        /// <inheritdoc />
        public bool Equals(AnchoredKey? x, AnchoredKey? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x is null || y is null)
            {
                return false;
            }

            return _dependency.Count == 0 || x.Id == y.Id;
        }

        /// <inheritdoc />
        public int GetHashCode(AnchoredKey obj) => 1;
    }

    /// <summary>模拟外层字典 <c>Container</c> 在值中持有内层字典 <c>Dependent</c>，而 <c>Dependent</c> 的比较器依赖 <c>Container</c> 非空的测试数据。</summary>
    private sealed class DependentDictionarySettingsData : ISettingsData
    {
        /// <summary>初始化跨字典比较器依赖测试设置数据。</summary>
        /// <param name="key1">第一个键。</param>
        /// <param name="key2">第二个键。</param>
        public DependentDictionarySettingsData(AnchoredKey key1, AnchoredKey key2)
        {
            Key1 = key1;
            Key2 = key2;
            Container = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["seed"] = "v1",
            };
            Dependent = new Dictionary<AnchoredKey, string>(new EmptyDictionaryCollidingComparer(Container))
            {
                [key1] = "a1",
                [key2] = "a2",
            };
            Container["nested"] = Dependent;
        }

        /// <summary>获取第一个键。</summary>
        public AnchoredKey Key1
        {
            get;
        }

        /// <summary>获取第二个键。</summary>
        public AnchoredKey Key2
        {
            get;
        }

        /// <summary>获取被比较器依赖的外层字典。</summary>
        public Dictionary<string, object> Container
        {
            get;
        }

        /// <summary>获取存放在外层字典值中且比较器依赖外层字典的内层字典。</summary>
        public Dictionary<AnchoredKey, string> Dependent
        {
            get;
        }

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
            Container.Clear();
            Dependent.Clear();
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not DependentDictionarySettingsData other)
            {
                return;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有跨字典比较器依赖测试数据的应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class DependentDictionaryApplicator(DependentDictionarySettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(DependentDictionarySettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>包含两个彼此强依赖对方非空才能区分同哈希键的字典的测试数据。</summary>
    private sealed class MutualDependentDictionariesSettingsData : ISettingsData
    {
        /// <summary>初始化不可满足互相内容依赖的两个非空字典。</summary>
        public MutualDependentDictionariesSettingsData()
        {
            var bootstrap = new Dictionary<int, int>
            {
                [0] = 0,
            };
            var comparerA = new EmptyDictionaryCollidingComparer(bootstrap);
            var comparerB = new EmptyDictionaryCollidingComparer(bootstrap);
            First = new Dictionary<AnchoredKey, string>(comparerA)
            {
                [new AnchoredKey(1, "a1")] = "v1",
                [new AnchoredKey(2, "a2")] = "v2",
            };
            Second = new Dictionary<AnchoredKey, string>(comparerB)
            {
                [new AnchoredKey(1, "b1")] = "v1",
                [new AnchoredKey(2, "b2")] = "v2",
            };
            comparerA.Dependency = Second;
            comparerB.Dependency = First;
        }

        /// <summary>获取第一个互相依赖字典。</summary>
        public Dictionary<AnchoredKey, string> First
        {
            get;
        }

        /// <summary>获取第二个互相依赖字典。</summary>
        public Dictionary<AnchoredKey, string> Second
        {
            get;
        }

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
            First.Clear();
            Second.Clear();
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not MutualDependentDictionariesSettingsData other)
            {
                return;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有不可满足互相内容依赖字典设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class MutualDependentDictionariesApplicator(MutualDependentDictionariesSettingsData data)
        : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(MutualDependentDictionariesSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>持有下界与上界均为 <see cref="int.MaxValue" /> 的一维与二维非零下界数组的测试设置数据。</summary>
    private sealed class MaxBoundArraySettingsData : ISettingsData
    {
        /// <summary>初始化包含 <see cref="int.MaxValue" /> 上界数组的测试数据。</summary>
        /// <param name="oneDKey">一维数组元素。</param>
        /// <param name="twoDKey">二维数组元素。</param>
        public MaxBoundArraySettingsData(ReferenceKey oneDKey, ReferenceKey twoDKey)
        {
            OneDimensional = Array.CreateInstance(typeof(object), [1], [int.MaxValue]);
            OneDimensional.SetValue(oneDKey, int.MaxValue);
            TwoDimensional = Array.CreateInstance(typeof(object), [1, 1], [int.MaxValue, int.MaxValue]);
            TwoDimensional.SetValue(twoDKey, int.MaxValue, int.MaxValue);
        }

        /// <summary>获取一维非零下界数组。</summary>
        public Array OneDimensional
        {
            get;
        }

        /// <summary>获取二维非零下界数组。</summary>
        public Array TwoDimensional
        {
            get;
        }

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
            if (source is not MaxBoundArraySettingsData other)
            {
                return;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有极限上界非零下界数组设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class MaxBoundArrayApplicator(MaxBoundArraySettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(MaxBoundArraySettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
    }

    /// <summary>带有可变大小写开关的自定义 <see cref="StringComparer" /> 子类。</summary>
    /// <param name="ignoreCase">初始是否忽略大小写。</param>
    private sealed class MutableCaseStringComparer(bool ignoreCase) : StringComparer
    {
        /// <summary>获取或设置是否忽略大小写。</summary>
        public bool IgnoreCase { get; set; } = ignoreCase;

        private StringComparer ActiveComparer => IgnoreCase ? OrdinalIgnoreCase : Ordinal;

        /// <inheritdoc />
        public override int Compare(string? x, string? y) => ActiveComparer.Compare(x, y);

        /// <inheritdoc />
        public override bool Equals(string? x, string? y) => ActiveComparer.Equals(x, y);

        /// <inheritdoc />
        public override int GetHashCode(string obj) => ActiveComparer.GetHashCode(obj);
    }

    /// <summary>同时持有自定义可变字符串比较器字典与内置字符串比较器字典的测试设置数据。</summary>
    /// <param name="customComparer">自定义可变字符串比较器。</param>
    private sealed class CustomStringComparerSettingsData(MutableCaseStringComparer customComparer) : ISettingsData
    {
        /// <summary>获取使用自定义可变比较器的字符串字典。</summary>
        public Dictionary<string, string> CustomMap
        {
            get;
        } = new(customComparer)
        {
            ["mode"] = "initial",
        };

        /// <summary>获取使用内置 <see cref="StringComparer.OrdinalIgnoreCase" /> 的字符串字典。</summary>
        public Dictionary<string, string> BuiltInMap
        {
            get;
        } = new(StringComparer.OrdinalIgnoreCase)
        {
            ["mode"] = "initial",
        };

        /// <inheritdoc />
        public int Version { get; private set; } = 1;

        /// <inheritdoc />
        public DateTime LastModified { get; } = DateTime.UtcNow;

        /// <inheritdoc />
        public void Reset()
        {
            CustomMap.Clear();
            BuiltInMap.Clear();
        }

        /// <inheritdoc />
        public void LoadFrom(ISettingsData source)
        {
            if (source is not CustomStringComparerSettingsData other)
            {
                return;
            }

            Version = other.Version;
        }
    }

    /// <summary>持有自定义可变字符串比较器设置数据的测试应用器。</summary>
    /// <param name="data">应用器拥有的设置数据实例。</param>
    private sealed class CustomStringComparerApplicator(CustomStringComparerSettingsData data) : IResetApplyAbleSettings
    {
        /// <inheritdoc />
        public ISettingsData Data => data;

        /// <inheritdoc />
        public Type DataType => typeof(CustomStringComparerSettingsData);

        /// <inheritdoc />
        public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void Reset() => data.Reset();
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
}
