#if WSA_TEST_HOOKS
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Workshop.Contracts.Interop;
using Workshop.Contracts.Testing;
using FaultPoints = Workshop.Contracts.Testing.FaultPoints;

namespace Workshop.Core.Tests.Testing
{
    /// <summary>The managed fault hook, driven through the WSA_FAULTS of the test process.</summary>
    [TestFixture]
    [Category("Unit")]
    public class FaultPointsTests
    {
        private static readonly string[] PointNames =
        {
            "provision.after_create_db",
            "provision.before_ready",
            "posting.after_stock_write",
            "posting.before_commit",
            "item.before_commit",
            "open.after_native_connect",
            "open.after_managed_connect",
            "close.during_critical_write",
            "diag.selftest",
            "provision.migrate",
            "provision.validate",
            "provision.reserve_barrier",
            "provision.catalog_refusal",
        };

        private const string AfterCreate = "provision.after_create_db";
        private const string Migrate = "provision.migrate";
        private const string Validate = "provision.validate";
        private const string Barrier = "provision.reserve_barrier";
        private const string Refusal = "provision.catalog_refusal";

        private string _previous;
        private RecordingLog _log;
        private RecordingEffects _effects;

        [SetUp]
        public void KeepSetting()
        {
            _previous = Environment.GetEnvironmentVariable("WSA_FAULTS");
            _log = new RecordingLog();
            _effects = new RecordingEffects();
            FaultPoints.Log = _log;
            FaultPoints.Effects = _effects;
            FaultPoints.ResetBarriers();
        }

        [TearDown]
        public void RestoreSetting()
        {
            FaultPoints.ResetBarriers();
            FaultPoints.Effects = null;
            FaultPoints.Log = null;
            Environment.SetEnvironmentVariable("WSA_FAULTS", _previous);
        }

        [Test]
        [Description("US2-AC4")]
        public void Reach_BlockNeverSignalled_ThrowsInjectedCodeAfterTimeout()
        {
            Set("diag.selftest:block:wsa07_never");

            var watch = Stopwatch.StartNew();
            var failure = Catch(() => FaultPoints.Reach("diag.selftest"));
            watch.Stop();

            Assert.That(failure, Is.Not.Null, "RED: a block that is never signalled did not fail");
            Assert.That(failure.Code, Is.EqualTo(9001), "RED: not the injected code");
            Assert.That(watch.ElapsedMilliseconds, Is.InRange(29950, 35000), "RED: the block did not end after 30 s");
        }

        [Test]
        [Description("US2-AC5")]
        public void Reach_UnknownOrMalformedSetting_DoesNothing()
        {
            Set("no.such.point:fail,diag.selftest,diag.selftest:explode,diag.selftest:delay:abc,diag.selftest:block:");

            Assert.That(() => FaultPoints.Reach("diag.selftest"), Throws.Nothing, "an ignored entry changed the point");
            Assert.That(() => FaultPoints.Reach("no.such.point"), Throws.Nothing, "an unknown point reported a fault");
        }

        [Test]
        [Description("US2-AC9")]
        public void Reach_AllNamesSetToFail_ThrowsInjectedCodeForEach()
        {
            Set(string.Join(",", Array.ConvertAll(PointNames, name => name + ":fail")));

            foreach (string name in PointNames)
            {
                var failure = Catch(() => FaultPoints.Reach(name));
                Assert.That(failure, Is.Not.Null, "RED: no failure at " + name);
                Assert.That(failure.Code, Is.EqualTo(9001), "RED: not the injected code at " + name);
            }

            Assert.That(FaultPoints.Names, Is.EquivalentTo(PointNames), "RED: the known names differ");
            Assert.That(new[] { 0, 1001, 2002, 4001, 9000 }, Does.Not.Contain(FaultPoints.InjectedFaultCode),
                "the injected code is already in use");

            Set(" diag.selftest:fail ,diag.selftest:explode,diag.selftest:delay:abc,diag.selftest");
            Assert.That(Catch(() => FaultPoints.Reach("diag.selftest")), Is.Not.Null,
                "RED: an ignored later entry replaced a valid one");

            Set("diag.selftest:fail,diag.selftest:delay:0");
            Assert.That(() => FaultPoints.Reach("diag.selftest"), Throws.Nothing, "the last valid entry did not win");
        }

        [Test]
        [Description("CC56-AC1")]
        public void Names_AfterContractChange56_EqualsTheDocumentedThirteenNames()
        {
            Assert.That(FaultPoints.Names, Has.Count.EqualTo(13), "RED: the registry does not hold thirteen names");
            Assert.That(FaultPoints.Names, Is.EquivalentTo(PointNames), "RED: the known names differ");
        }

        [Test]
        [Description("CC56-AC2")]
        public void Reach_ModeNotAllowedAtPoint_IsIgnored()
        {
            Set(Migrate + ":alter_creator," + Migrate + ":fail_and_hold," + Validate + ":alter_creator,diag.selftest:hold,"
                + AfterCreate + ":barrier:2," + Barrier + ":hold," + Refusal + ":hold,"
                + AfterCreate + ":schema_version," + Migrate + ":refuse:target=all:phase=after_create");

            foreach (string point in new[] { Migrate, Validate, "diag.selftest", AfterCreate, Barrier, Refusal })
            {
                Assert.That(() => FaultPoints.Reach(point, Context()), Throws.Nothing, "RED: a disallowed mode acted at " + point);
                Assert.That(FaultPoints.ActiveMode(point), Is.Null, "RED: a disallowed mode is active at " + point);
            }

            Assert.That(_effects.Calls, Is.Empty, "RED: a disallowed mode reached the effects");
        }

        [Test]
        [Description("CC56-AC2")]
        public void Reach_UnknownKeyOrBadValue_IsIgnored()
        {
            Set(Barrier + ":barrier:2:parties=3," + Barrier + ":barrier:abc," + Barrier + ":barrier:," + Barrier + ":barrier,"
                + Refusal + ":refuse:target=none:phase=after_create," + Refusal + ":refuse:target=all:phase=after_create:x=1,"
                + AfterCreate + ":hold:x=1," + AfterCreate + ":delay:-5," + Migrate + ":timeout:later");

            foreach (string point in new[] { Barrier, Refusal, AfterCreate, Migrate })
            {
                Assert.That(() => FaultPoints.Reach(point, Context()), Throws.Nothing, "RED: a malformed entry acted at " + point);
                Assert.That(FaultPoints.ActiveMode(point), Is.Null, "RED: a malformed entry is active at " + point);
            }

            Assert.That(_effects.Calls, Is.Empty, "RED: a malformed entry reached the effects");
        }

        [Test]
        [Description("CC56-AC2")]
        public void Reach_LastValidEntryOfPointWins()
        {
            Set(AfterCreate + ":hold," + AfterCreate + ":drop_connection," + AfterCreate + ":alter_creator:bogus," + AfterCreate + ":explode");

            Assert.That(FaultPoints.ActiveMode(AfterCreate), Is.EqualTo("drop_connection"), "RED: the last valid entry did not win");
            FaultPoints.Reach(AfterCreate, Context());
            Assert.That(_effects.Calls, Is.EqualTo(new[] { "DropConnection" }), "RED: the wrong effect ran");

            Set(Migrate + ":fail," + Migrate + ":hold");
            Assert.That(FaultPoints.ActiveMode(Migrate), Is.EqualTo("hold"), "RED: a later valid entry did not replace fail");
        }

        [Test]
        [Description("CC56-AC2")]
        public void Reach_FailDelayBlockAtNewPoints_StillWork()
        {
            string[] newPoints = { Migrate, Validate, Barrier, Refusal };
            foreach (string point in newPoints)
            {
                Set(point + ":fail");
                var failure = Catch(() => FaultPoints.Reach(point));
                Assert.That(failure, Is.Not.Null, "RED: fail did not fail at " + point);
                Assert.That(failure.Code, Is.EqualTo(9001), "RED: not the injected code at " + point);

                Set(point + ":delay:0");
                Assert.That(() => FaultPoints.Reach(point), Throws.Nothing, "RED: delay failed at " + point);
                Assert.That(FaultPoints.ActiveMode(point), Is.EqualTo("delay"), "RED: delay is not the active mode at " + point);

                string eventName = "wsa07_cc56_" + Guid.NewGuid().ToString("N");
                using (new EventWaitHandle(true, EventResetMode.ManualReset, eventName))
                {
                    Set(point + ":block:" + eventName);
                    Assert.That(() => FaultPoints.Reach(point), Throws.Nothing, "RED: a signalled block failed at " + point);
                }
            }
        }

        [Test]
        [Description("CC56-AC6")]
        public void Reach_MigrateAndValidateModes_AcceptedAndAlterCreatorOrFailAndHoldRejected()
        {
            foreach (string point in new[] { Migrate, Validate })
            {
                foreach (string mode in new[] { "hold", "drop_connection", "timeout", "hang" })
                {
                    Set(point + ":" + mode);
                    Assert.That(FaultPoints.ActiveMode(point), Is.EqualTo(mode), "RED: " + mode + " is not accepted at " + point);
                }

                foreach (string mode in new[] { "alter_creator", "fail_and_hold" })
                {
                    Set(point + ":" + mode);
                    Assert.That(FaultPoints.ActiveMode(point), Is.Null, "RED: " + mode + " is accepted at " + point);
                    Assert.That(() => FaultPoints.Reach(point, Context()), Throws.Nothing, "RED: " + mode + " acted at " + point);
                }
            }

            Assert.That(_effects.Calls, Is.Empty, "RED: a rejected mode reached the effects");
        }

        [Test]
        [Description("CC56-AC3")]
        public void Reach_AfterCreateHold_CallsHoldAndReturns()
        {
            Set(AfterCreate + ":hold");

            Assert.That(() => FaultPoints.Reach(AfterCreate, Context()), Throws.Nothing, "RED: hold failed the step");
            Assert.That(_effects.Calls, Is.EqualTo(new[] { "Hold" }), "RED: Hold was not called once");
        }

        [Test]
        [Description("CC56-AC3")]
        public void Reach_AfterCreateFailAndHold_CallsHoldThenThrowsInjectedCode()
        {
            Set(AfterCreate + ":fail_and_hold");

            var failure = Catch(() => FaultPoints.Reach(AfterCreate, Context()));

            Assert.That(failure, Is.Not.Null, "RED: fail_and_hold did not fail");
            Assert.That(failure.Code, Is.EqualTo(9001), "RED: not the injected code");
            Assert.That(_effects.Calls, Is.EqualTo(new[] { "Hold" }), "RED: Hold was not called once before the failure");
        }

        [Test]
        [Description("CC56-AC4")]
        public void Reach_DropConnectionAndAlterCreator_CallTheirEffectOnceWithDatabaseNameAndOperationId()
        {
            var context = Context();

            Set(AfterCreate + ":drop_connection");
            FaultPoints.Reach(AfterCreate, context);
            Set(AfterCreate + ":alter_creator");
            FaultPoints.Reach(AfterCreate, context);
            Set(Migrate + ":drop_connection");
            FaultPoints.Reach(Migrate, context);

            Assert.That(_effects.Calls, Is.EqualTo(new[] { "DropConnection", "AlterCreator", "DropConnection" }), "RED: wrong effects");
            foreach (FaultContext seen in _effects.Contexts)
            {
                Assert.That(seen.DatabaseName, Is.EqualTo(context.DatabaseName), "RED: wrong database name");
                Assert.That(seen.OperationId, Is.EqualTo(context.OperationId), "RED: wrong operation id");
            }
        }

        [Test]
        [Description("CC56-AC5")]
        public void Reach_SeamModeWithoutEffects_ThrowsInjectedCodeAndLogsWarning()
        {
            FaultPoints.Effects = null;
            Set(AfterCreate + ":hold");

            var failure = Catch(() => FaultPoints.Reach(AfterCreate, Context()));

            Assert.That(failure, Is.Not.Null, "RED: a seam mode without effects passed silently");
            Assert.That(failure.Code, Is.EqualTo(9001), "RED: not the injected code");
            Assert.That(_log.Warnings, Has.Some.Contains("IFaultEffects").And.Contains(AfterCreate), "RED: no warning names the missing seam");
        }

        [Test]
        [Description("CC56-AC7")]
        public void Reach_Timeout_ThrowsFaultTimeoutExceptionAtOnce()
        {
            Set(AfterCreate + ":timeout");

            var watch = Stopwatch.StartNew();
            Assert.That(() => FaultPoints.Reach(AfterCreate, Context()), Throws.TypeOf<FaultTimeoutException>(), "RED: no FaultTimeoutException");
            watch.Stop();

            Assert.That(watch.ElapsedMilliseconds, Is.LessThan(5000), "RED: the timeout did not come at once");
            Assert.That(new FaultTimeoutException("x"), Is.InstanceOf<TimeoutException>(), "RED: not a TimeoutException");
        }

        [Test]
        [Description("CC56-AC7")]
        public void Reach_HangThenTokenCancelled_ThrowsFaultTimeoutException()
        {
            Set(Migrate + ":hang");

            using (var source = new CancellationTokenSource())
            {
                var context = new FaultContext("wsa_test_db", Guid.NewGuid(), source.Token);
                Task.Run(() =>
                {
                    Thread.Sleep(300);
                    source.Cancel();
                });

                var watch = Stopwatch.StartNew();
                Assert.That(() => FaultPoints.Reach(Migrate, context), Throws.TypeOf<FaultTimeoutException>(), "RED: no FaultTimeoutException");
                watch.Stop();

                Assert.That(watch.ElapsedMilliseconds, Is.InRange(200, 10000), "RED: hang did not wait for the token");
            }
        }

        [Test]
        [Description("CC56-AC7")]
        public void Reach_HangWithoutToken_ThrowsInjectedCodeAfterThirtySeconds()
        {
            Set(Validate + ":hang");

            var watch = Stopwatch.StartNew();
            var failure = Catch(() => FaultPoints.Reach(Validate, Context()));
            watch.Stop();

            Assert.That(failure, Is.Not.Null, "RED: a hang without a token did not fail");
            Assert.That(failure.Code, Is.EqualTo(9001), "RED: not the injected code");
            Assert.That(watch.ElapsedMilliseconds, Is.InRange(29950, 35000), "RED: the hang did not end after 30 s");
        }

        [Test]
        [Description("CC56-AC7")]
        public void StateCheckTimesOut_TimeoutAndHang_TrueAndOtherModesFalse()
        {
            Set(Migrate + ":timeout");
            Assert.That(FaultPoints.StateCheckTimesOut(Migrate), Is.True, "RED: timeout is not reported");
            Assert.That(FaultPoints.StateCheckTimesOut(Validate), Is.False, "RED: another point is reported");

            Set(AfterCreate + ":hang");
            Assert.That(FaultPoints.StateCheckTimesOut(AfterCreate), Is.True, "RED: hang is not reported");

            foreach (string setting in new[] { Migrate + ":hold", Migrate + ":fail", Migrate + ":delay:0", Migrate + ":drop_connection", "diag.selftest:fail", string.Empty })
            {
                Set(setting);
                Assert.That(FaultPoints.StateCheckTimesOut(Migrate), Is.False, "RED: reported for '" + setting + "'");
            }

            Environment.SetEnvironmentVariable("WSA_FAULTS", null);
            Assert.That(FaultPoints.StateCheckTimesOut(Migrate), Is.False, "RED: reported with no setting");
        }

        [Test]
        [Description("CC56-AC8")]
        public void Reach_ValidateConsumerModes_ReturnsNormallyAndActiveModeReportsTheToken()
        {
            foreach (string mode in new[] { "schema_version", "missing_mapping", "identity_mismatch" })
            {
                Set(Validate + ":" + mode);

                Assert.That(() => FaultPoints.Reach(Validate, Context()), Throws.Nothing, "RED: " + mode + " failed the step");
                Assert.That(FaultPoints.ActiveMode(Validate), Is.EqualTo(mode), "RED: " + mode + " is not reported");
            }

            Assert.That(_effects.Calls, Is.Empty, "RED: a consumer mode reached the effects");
        }

        [Test]
        [Description("CC56-AC9")]
        public void Reach_BarrierTwoParties_BothCallersPassTogether()
        {
            Set(Barrier + ":barrier:2");

            var first = Task.Run(() => FaultPoints.Reach(Barrier));
            Assert.That(first.Wait(500), Is.False, "RED: the first caller passed before the second arrived");

            var second = Task.Run(() => FaultPoints.Reach(Barrier));

            Assert.That(Task.WaitAll(new[] { first, second }, 10000), Is.True, "RED: the callers did not pass together");
            Assert.That(first.IsFaulted || second.IsFaulted, Is.False, "RED: a caller failed");
        }

        [Test]
        [Description("CC56-AC9")]
        public void Reach_BarrierPartiesOneSeventeenOrNotNumeric_IsIgnored()
        {
            foreach (string setting in new[] { "barrier:1", "barrier:17", "barrier:0", "barrier:-2", "barrier:two", "barrier:2.5" })
            {
                Set(Barrier + ":" + setting);

                var watch = Stopwatch.StartNew();
                Assert.That(() => FaultPoints.Reach(Barrier), Throws.Nothing, "RED: '" + setting + "' acted");
                Assert.That(watch.ElapsedMilliseconds, Is.LessThan(5000), "RED: '" + setting + "' blocked");
                Assert.That(FaultPoints.ActiveMode(Barrier), Is.Null, "RED: '" + setting + "' is active");
            }

            foreach (string parties in new[] { "2", "16" })
            {
                Set(Barrier + ":barrier:" + parties);
                Assert.That(FaultPoints.ActiveMode(Barrier), Is.EqualTo("barrier"), "RED: barrier:" + parties + " is not accepted");
            }
        }

        [Test]
        [Description("CC56-AC10")]
        public void Reach_BarrierLoneCaller_ThrowsInjectedCodeAfterThirtySeconds()
        {
            Set(Barrier + ":barrier:2");

            var watch = Stopwatch.StartNew();
            var failure = Catch(() => FaultPoints.Reach(Barrier));
            watch.Stop();

            Assert.That(failure, Is.Not.Null, "RED: a lone caller did not fail");
            Assert.That(failure.Code, Is.EqualTo(9001), "RED: not the injected code");
            Assert.That(watch.ElapsedMilliseconds, Is.InRange(29950, 35000), "RED: the wait did not end after 30 s");
        }

        [Test]
        [Description("CC56-AC10")]
        public void ResetBarriers_AfterFailedRepeat_NextRepeatStartsClean()
        {
            Set(Barrier + ":barrier:2");

            var stray = Task.Run(() => FaultPoints.Reach(Barrier));
            Assert.That(stray.Wait(300), Is.False, "RED: the stray caller passed alone");

            FaultPoints.ResetBarriers();

            Assert.That(Task.WaitAny(new Task[] { stray }, 10000), Is.EqualTo(0), "RED: the stray caller stayed at the barrier");
            Assert.That(stray.IsFaulted, Is.True, "RED: the stray caller passed");
            Assert.That(((InteropException)stray.Exception.GetBaseException()).Code, Is.EqualTo(9001), "RED: not the injected code");

            var first = Task.Run(() => FaultPoints.Reach(Barrier));
            var second = Task.Run(() => FaultPoints.Reach(Barrier));

            Assert.That(Task.WaitAll(new[] { first, second }, 10000), Is.True, "RED: the next repeat did not start clean");
        }

        [Test]
        [Description("CC56-AC11")]
        public void CatalogRefusal_Parse_AcceptsEveryValidTargetAndPhasePair()
        {
            var pairs = new[]
            {
                Tuple.Create("ready", "after_create", CatalogRefusalTarget.Ready, CatalogRefusalPhase.AfterCreate),
                Tuple.Create("failed", "after_create", CatalogRefusalTarget.Failed, CatalogRefusalPhase.AfterCreate),
                Tuple.Create("all", "after_create", CatalogRefusalTarget.All, CatalogRefusalPhase.AfterCreate),
                Tuple.Create("all", "before_create", CatalogRefusalTarget.All, CatalogRefusalPhase.BeforeCreate),
            };

            foreach (var pair in pairs)
            {
                var refusal = CatalogRefusal.Parse("refuse:target=" + pair.Item1 + ":phase=" + pair.Item2);

                Assert.That(refusal, Is.Not.Null, "RED: " + pair.Item1 + "/" + pair.Item2 + " is rejected");
                Assert.That(refusal.Target, Is.EqualTo(pair.Item3), "RED: wrong target for " + pair.Item1 + "/" + pair.Item2);
                Assert.That(refusal.Phase, Is.EqualTo(pair.Item4), "RED: wrong phase for " + pair.Item1 + "/" + pair.Item2);
            }

            Set(Refusal + ":refuse:target=all:phase=before_create");
            Assert.That(FaultPoints.ActiveMode(Refusal), Is.EqualTo("refuse"), "RED: the point does not accept a valid refusal");
        }

        [Test]
        [Description("CC56-AC11")]
        public void CatalogRefusal_Parse_RejectsBeforeCreateWithReadyOrFailedAndOtherValues()
        {
            string[] rejected =
            {
                "refuse:target=ready:phase=before_create",
                "refuse:target=failed:phase=before_create",
                "refuse:target=none:phase=after_create",
                "refuse:target=all:phase=during",
                "refuse:target=all",
                "refuse:phase=after_create",
                "refuse:target=all:phase=after_create:x=1",
                "refuse:target=all:target=ready:phase=after_create",
                "refuse:target=ALL:phase=after_create",
                "hold:target=all:phase=after_create",
                "refuse",
                string.Empty,
                null,
            };

            foreach (string text in rejected)
            {
                Assert.That(CatalogRefusal.Parse(text), Is.Null, "RED: '" + text + "' is accepted");
            }

            Set(Refusal + ":refuse:target=ready:phase=before_create");
            Assert.That(FaultPoints.ActiveMode(Refusal), Is.Null, "RED: the point accepts before_create with ready");
        }

        [Test]
        [Description("CC56-AC13")]
        public void FaultRepeat_Run_DefaultsToTwentyRepeatsAndResetsBarrierThenEffectsThenCallerBeforeEach()
        {
            Set(Barrier + ":barrier:2");
            var events = new List<string>();
            Task stray = null;
            _effects.OnReset = () => events.Add("effects:barrierGone=" + (stray == null || Task.WaitAny(new[] { stray }, 5000) == 0));

            Assert.That(FaultRepeat.FixedCount, Is.EqualTo(20), "RED: the fixed count is not 20");
            FaultRepeat.Run(
                repeat => events.Add("reset:" + repeat),
                repeat =>
                {
                    events.Add("body:" + repeat);
                    stray = Task.Run(() => FaultPoints.Reach(Barrier));
                    SpinWait.SpinUntil(() => _log.Count("reached") == repeat, 5000);
                    Thread.Sleep(100);
                });

            var expected = new List<string>();
            for (int repeat = 1; repeat <= 20; repeat++)
            {
                expected.Add("effects:barrierGone=True");
                expected.Add("reset:" + repeat);
                expected.Add("body:" + repeat);
            }

            Assert.That(events, Is.EqualTo(expected), "RED: wrong repeats or wrong order");
        }

        [Test]
        [Description("CC56-AC14")]
        public void FaultRepeat_Run_FailingRepeatIsLoggedAsRepeatIOfNAndTheOriginalExceptionReachesTheCaller()
        {
            var original = new InvalidOperationException("boom");
            var ran = new List<int>();

            var caught = Assert.Throws<InvalidOperationException>(
                () => FaultRepeat.Run(
                    repeat => { },
                    repeat =>
                    {
                        ran.Add(repeat);
                        if (repeat == 3)
                        {
                            throw original;
                        }
                    },
                    5),
                "RED: the repeat failure did not reach the caller");

            Assert.That(caught, Is.SameAs(original), "RED: the exception was replaced");
            Assert.That(ran, Is.EqualTo(new[] { 1, 2, 3 }), "RED: the run did not stop at the failing repeat");
            Assert.That(_log.All, Has.Some.Contains("repeat 3 of 5"), "RED: the failure is not logged as repeat 3 of 5");
        }

        [Test]
        [Description("CC56-AC2")]
        public void Reach_IgnoredEntries_LogOneWarningEachNamingEntryAndReason()
        {
            var expected = new Dictionary<string, string>
            {
                { "no.such.point:fail", "unknown point" },
                { "diag.selftest", "malformed" },
                { "diag.selftest:explode", "unknown mode" },
                { "provision.before_ready:hold", "not allowed" },
                { "diag.selftest:delay:abc", "invalid value" },
                { Barrier + ":barrier:17", "invalid value" },
                { Refusal + ":refuse:target=ready:phase=before_create", "invalid value" },
            };
            Set(string.Join(",", expected.Keys));

            Assert.That(() => FaultPoints.Reach("diag.selftest"), Throws.Nothing, "an ignored entry changed the point");

            foreach (KeyValuePair<string, string> entry in expected)
            {
                string[] lines = _log.Warnings.FindAll(line => line.Contains("'" + entry.Key + "'")).ToArray();
                Assert.That(lines, Has.Length.EqualTo(1), "RED: not one warning for the ignored entry " + entry.Key);
                Assert.That(lines[0], Does.Contain(entry.Value), "RED: the line of " + entry.Key + " does not give the reason: " + lines[0]);
            }

            Assert.That(_log.Warnings, Has.Count.EqualTo(expected.Count), "RED: the warnings are not one per ignored entry");
        }

        [Test]
        [Description("CC56-AC2")]
        public void Reach_ModeNotAllowedAtPoint_LogLineListsTheAllowedModes()
        {
            Set("provision.before_ready:hold," + Migrate + ":alter_creator");

            FaultPoints.Reach("provision.before_ready");

            string before = _log.Warnings.Find(line => line.Contains("'provision.before_ready:hold'"));
            Assert.That(before, Is.Not.Null, "RED: no warning for provision.before_ready:hold");
            Assert.That(before, Does.Contain("fail").And.Contain("delay").And.Contain("block"), "RED: the allowed modes are not listed: " + before);
            Assert.That(before, Does.Not.Contain("drop_connection"), "RED: a mode of another point is listed as allowed");

            string migrate = _log.Warnings.Find(line => line.Contains("'" + Migrate + ":alter_creator'"));
            Assert.That(migrate, Is.Not.Null, "RED: no warning for " + Migrate + ":alter_creator");
            Assert.That(migrate, Does.Contain("not allowed").And.Contain("hold").And.Contain("hang"), "RED: the modes of the point are not listed: " + migrate);
        }

        [Test]
        [Description("CC56-AC2")]
        public void Reach_ValidBlankAndStartupEntries_LogNoIgnoredLine()
        {
            Set("diag.selftest:delay:0,launcher.unhandled_error:throw,shell.start_failure:fail,,  ,"
                + Validate + ":schema_version," + Barrier + ":barrier:2," + Refusal + ":refuse:target=all:phase=after_create,"
                + AfterCreate + ":fail_and_hold," + Migrate + ":hang,diag.selftest:delay:0,");

            FaultPoints.Reach("diag.selftest");

            Assert.That(_log.Warnings, Is.Empty, "RED: a valid, blank or startup entry was reported as ignored");
            Assert.That(_log.All.FindAll(line => line.Contains("ignored")), Is.Empty, "RED: a line says an entry was ignored");
        }

        [Test]
        [Description("CC56-AC2")]
        public void Reach_IgnoredEntryRepeated_LogsOncePerEntryAndSetting()
        {
            Set("diag.selftest:explode,diag.selftest:explode,no.such.point:fail");

            for (int index = 0; index < 3; index++)
            {
                FaultPoints.Reach("diag.selftest");
                FaultPoints.Reach(Migrate, Context());
                FaultPoints.ActiveMode("diag.selftest");
                FaultPoints.StateCheckTimesOut(Validate);
            }

            Assert.That(_log.Count("'diag.selftest:explode'"), Is.EqualTo(1), "RED: the repeated entry is not logged exactly once");
            Assert.That(_log.Count("'no.such.point:fail'"), Is.EqualTo(1), "RED: the unknown point is not logged exactly once");

            Set("diag.selftest:explode,diag.selftest:bogus");
            FaultPoints.Reach("diag.selftest");
            FaultPoints.Reach("diag.selftest");
            Assert.That(_log.Count("'diag.selftest:bogus'"), Is.EqualTo(1), "RED: the entry of the new setting is not logged exactly once");

            var other = new RecordingLog();
            FaultPoints.Log = other;
            FaultPoints.Reach("diag.selftest");
            FaultPoints.Reach("diag.selftest");
            Assert.That(other.Count("ignored"), Is.EqualTo(2), "RED: a new log sink does not get one line per ignored entry");
        }

        private static FaultContext Context()
        {
            return new FaultContext("wsa_test_company", Guid.Parse("11111111-2222-3333-4444-555555555555"));
        }

        private static void Set(string faults)
        {
            Environment.SetEnvironmentVariable("WSA_FAULTS", faults);
        }

        private static InteropException Catch(Action reach)
        {
            try
            {
                reach();
                return null;
            }
            catch (InteropException e)
            {
                return e;
            }
        }

        private sealed class RecordingEffects : IFaultEffects
        {
            private readonly object _gate = new object();

            public List<string> Calls { get; } = new List<string>();

            public List<FaultContext> Contexts { get; } = new List<FaultContext>();

            public Action OnReset { get; set; }

            public void Hold(FaultContext context)
            {
                Record("Hold", context);
            }

            public void DropConnection(FaultContext context)
            {
                Record("DropConnection", context);
            }

            public void AlterCreator(FaultContext context)
            {
                Record("AlterCreator", context);
            }

            public void Reset()
            {
                OnReset?.Invoke();
            }

            private void Record(string call, FaultContext context)
            {
                lock (_gate)
                {
                    Calls.Add(call);
                    Contexts.Add(context);
                }
            }
        }

        private sealed class RecordingLog : IInteropLog
        {
            private readonly object _gate = new object();

            public List<string> Warnings { get; } = new List<string>();

            public List<string> All { get; } = new List<string>();

            public int Count(string fragment)
            {
                lock (_gate)
                {
                    return All.FindAll(line => line.Contains(fragment)).Count;
                }
            }

            public void Info(string text)
            {
                Add(text, false);
            }

            public void Warn(string text)
            {
                Add(text, true);
            }

            public void Error(string text)
            {
                Add(text, true);
            }

            private void Add(string text, bool warning)
            {
                lock (_gate)
                {
                    All.Add(text);
                    if (warning)
                    {
                        Warnings.Add(text);
                    }
                }
            }
        }
    }
}
#endif
