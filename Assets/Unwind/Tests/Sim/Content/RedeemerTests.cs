using NUnit.Framework;
using Unity.Entities;
using Unity.Mathematics;
using Unwind.Content;
using Unwind.Sim.Tests.Moves;

namespace Unwind.Sim.Tests.Content
{
    /// <summary>
    /// The Redeemer's moves stepped tick by tick. Each trace lists runs of pose and phase (N neutral, S
    /// startup, A active, R recovery), '*' while a hit is offered, as the old move scripts produced them.
    /// </summary>
    public class RedeemerTests
    {
        BlobAssetReference<MoveSetBlob> _set;
        MoveHarness _h;

        [OneTimeSetUp]
        public void Build() => _set = Redeemer.BuildMoves();

        [OneTimeTearDown]
        public void Dispose() => _set.Dispose();

        [SetUp]
        public void SetUp() => _h = new MoveHarness(_set, ownsSet: false);

        [TearDown]
        public void TearDown() => _h.Dispose();

        ref MoveDef Def(short id) => ref _set.Value.Moves[id];

        [TestCase(CommonMove.Stand, 45, "0Nx9 1Nx9 2Nx9 1Nx9 0Nx9")]
        [TestCase(CommonMove.ForwardWalk, 10, "0Nx10")]
        [TestCase(CommonMove.BackWalk, 10, "0Nx10")]
        [TestCase(CommonMove.StandToCrouch, 100, "1Nx3 400Nx3")]
        [TestCase(CommonMove.CrouchToStand, 100, "400Nx3 1Nx3")]
        [TestCase(CommonMove.Crouch, 36, "400Nx9 401Nx9 402Nx9 401Nx9")]
        [TestCase(CommonMove.JumpPre, 100, "0Sx3")]
        [TestCase(CommonMove.Jump, 10, "0Nx10")]
        [TestCase(CommonMove.JumpLand, 100, "0Nx5")]
        public void CommonMoveFrameData(CommonMove move, int maxTicks, string expected) =>
            Assert.AreEqual(expected, _h.Trace((short)move, maxTicks));

        [TestCase(Redeemer.LightPunch, "100Sx3 101Sx3 102A*x3 101Rx3 100Rx3")]
        [TestCase(Redeemer.Rekka1, "200Sx3 201Sx3 201A*x3 201Rx3 200Rx19")]
        [TestCase(Redeemer.Rekka2, "200Sx3 201Sx3 201A*x3 201Rx3 200Rx19")]
        [TestCase(Redeemer.Rekka3, "200Sx3 201Sx3 201A*x3 201Rx3 200Rx3")]
        [TestCase(Redeemer.AirBackDash, "0Sx10")]
        [TestCase(Redeemer.AirForwardDash, "0Sx20")]
        public void MoveFrameData(short move, string expected) => Assert.AreEqual(expected, _h.Trace(move));

        [Test]
        public void ForwardRunLoopsUntilReleased()
        {
            _h.Input("6 5 6");
            Assert.AreEqual("0Sx10", _h.Trace(Redeemer.ForwardRun, 10));
        }

        [TestCase(9, HitLevel.Two, "5100Nx2 5101Nx5 5100Nx2")]
        [TestCase(4, HitLevel.One, "5001Nx4")]
        public void HitstunPosesByLevelAndLength(int ticks, HitLevel level, string expected)
        {
            _h.Env.Stun = new Stun { Ticks = ticks, Level = level };
            Assert.AreEqual(expected, _h.Trace((short)CommonMove.Hitstun));
        }

        [Test]
        public void HitstunWithAPoseOverridePlaysOnlyTheOverride()
        {
            _h.Env.Stun = new Stun { Ticks = 9, OverridePose = true, PoseOverride = 777 };
            Assert.AreEqual("777Nx9", _h.Trace((short)CommonMove.Hitstun));
        }

        [Test]
        public void BlockstunHoldsTheBlockPoseOfItsLevel()
        {
            _h.Env.Stun = new Stun { Ticks = 5, Level = HitLevel.Three };
            Assert.AreEqual("5700Nx5", _h.Trace((short)CommonMove.Blockstun));
        }

        [TestCase("9", 4.65f)]
        [TestCase("7", -3.5f)]
        [TestCase("8", 0f)]
        public void JumpPreLaunchesFromTheEntryStick(string stick, float x)
        {
            _h.Input(stick);
            _h.Start((short)CommonMove.JumpPre);
            Assert.AreEqual(2.8f, _h.A.Body.FrictionScale);
            for (var i = 0; i < 3; i++) _h.Tick();
            Assert.AreEqual(-1, _h.A.State.MoveId);
            Assert.AreEqual(new float2(x, 6.5f), _h.A.Body.FreeVelocity);
            Assert.AreEqual(Posture.Airborne, _h.A.State.Posture);
            Assert.AreEqual(1, _h.A.Body.UngroundTicks);
            Assert.AreEqual(1f, _h.A.Body.FrictionScale);
        }

        [Test]
        public void JumpGoesToJumpLandOnLanding()
        {
            _h.Start((short)CommonMove.Jump);
            _h.Tick();
            _h.A.State.AirActionsUsed = 1;
            Assert.IsTrue(MoveReactions.OnLanded(ref _h.A, ref _set.Value, _h.Env));
            Assert.AreEqual((int)CommonMove.JumpLand, _h.A.State.MoveId);
            Assert.AreEqual(0, _h.A.State.AirActionsUsed);
            Assert.IsTrue(_h.A.State.Has(MoveFlags.Iasa));
            Assert.IsFalse(_h.A.State.Has(MoveFlags.KaraWindowOpen));
        }

        [Test]
        public void WalksDriveTowardTheirSpeeds()
        {
            _h.Start((short)CommonMove.ForwardWalk);
            for (var i = 0; i < 5; i++) _h.Tick();
            Assert.AreEqual(4.5f, _h.A.Body.FreeVelocity.x, 1e-4f);
            _h.Start((short)CommonMove.BackWalk);
            for (var i = 0; i < 5; i++) _h.Tick();
            Assert.AreEqual(-3.5f, _h.A.Body.FreeVelocity.x, 1e-4f);
        }

        [Test]
        public void ForwardRunBurstsThenDrivesAndEndsOnLeavingForward()
        {
            _h.Input("6 5 6");
            var choice = _h.Choose();
            Assert.AreEqual(Redeemer.ForwardRun, choice.MoveId);
            Assert.AreEqual(Direction.Forward, choice.EntryDirection);
            MoveLifecycle.Start(ref _h.A, ref _set.Value, choice, _h.Env);
            Assert.AreEqual(10f, _h.A.Body.FreeVelocity.x);
            _h.Tick();
            Assert.AreEqual(7.5f, _h.A.Body.FreeVelocity.x, 1e-4f, "one tick of 200/s brings 10 down to the run speed");
            _h.Input("6 5 6 5");
            Assert.IsTrue(_h.Tick());
        }

        [Test]
        public void BackDashWaitsForLandingWithoutFriction()
        {
            Assert.AreEqual("0Sx10", _h.Trace(Redeemer.BackDash, 10));
            Assert.AreEqual(new float2(-4.5f, 1.8f), _h.A.Body.FreeVelocity);
            Assert.IsTrue(_h.A.Body.IgnoreFriction);
            Assert.AreEqual(Posture.Airborne, _h.A.State.Posture);
            MoveReactions.OnLanded(ref _h.A, ref _set.Value, _h.Env);
            Assert.IsTrue(_h.Tick(), "the move ends on the tick after landing");
            Assert.IsFalse(_h.A.Body.IgnoreFriction);
        }

        [Test]
        public void AirForwardDashHaltsBurstsAndDecays()
        {
            _h.A.Body.FreeVelocity = new float2(3, -2);
            _h.Start(Redeemer.AirForwardDash);
            Assert.AreEqual(float2.zero, _h.A.Body.FreeVelocity);
            Assert.AreEqual(1, _h.A.State.AirActionsUsed);
            Assert.IsTrue(_h.A.Body.IgnoreGravity);
            while (!_h.Tick()) { }
            Assert.AreEqual(11f * math.pow(0.9f, 4), _h.A.Body.FreeVelocity.x, 1e-4f);
            Assert.IsFalse(_h.A.Body.IgnoreGravity);
        }

        [Test]
        public void AirBackDashBurstsBackward()
        {
            _h.Start(Redeemer.AirBackDash);
            Assert.AreEqual(new float2(-5, 0), _h.A.Body.FreeVelocity);
            Assert.AreEqual(1, _h.A.State.AirActionsUsed);
        }

        [Test]
        public void HitsMatchTheOldHitData()
        {
            _h.Start(Redeemer.LightPunch);
            for (var i = 0; i < 6; i++) _h.Tick();
            var light = _h.A.Hit.Spec;
            Assert.AreEqual((HitLevel.One, 20f, 9, 5, 5, 2), (light.Level, light.Damage, light.Hitstun, light.Blockstun, light.HitstopOnHit, light.HitstopOnBlock));
            Assert.AreEqual(AttackDirection.AttackerToVictim, light.Direction);
            Assert.AreEqual((new float2(2.5f, 0), new float2(1, 0), new float2(-1.5f, 0)), (light.HitKnockback, light.BlockKnockback, light.BlockSelfKnockback));

            ref var launcher = ref Def(Redeemer.Rekka3).Hits[0];
            Assert.AreEqual((HitLevel.Five, 40f, 25, 8, 20, 0, true), (launcher.Level, launcher.Damage, launcher.Hitstun, launcher.Blockstun, launcher.HitstopOnHit, launcher.HitstopOnBlock, launcher.Launcher));
            Assert.AreEqual(new float2(2, 7), launcher.HitKnockback);
            Assert.AreEqual(new float2(0.5f, 0), Def(Redeemer.Rekka1).Hits[0].HitKnockback);
        }

        [Test]
        public void LightPunchPlaysSoundZeroOnHit()
        {
            _h.Start(Redeemer.LightPunch);
            Assert.AreEqual(0, MoveReactions.OnHitConnected(ref _h.A, new HitSignals { DealtHit = true }));
        }

        [TestCase(Redeemer.LightPunch, "5AtkP", MoveCategory.Normal, Posture.Standing, false, Motion.DisallowAnyUp, Buttons.Light, 6)]
        [TestCase(Redeemer.ForwardRun, "ForwardRun", MoveCategory.Movement, Posture.Standing, false, Motion.DoubleTap6, Buttons.None, 15)]
        [TestCase(Redeemer.Rekka1, "Rekka1", MoveCategory.Special, Posture.Standing, false, Motion.QuarterBack, Buttons.Light, 21)]
        [TestCase(Redeemer.Rekka2, "Rekka2", MoveCategory.Special, Posture.Standing, true, Motion.QuarterBack, Buttons.Light, 21)]
        [TestCase(Redeemer.Rekka3, "Rekka3", MoveCategory.Special, Posture.Standing, true, Motion.QuarterBack, Buttons.Light, 21)]
        [TestCase(Redeemer.BackDash, "BDash", MoveCategory.Movement, Posture.Standing, false, Motion.DoubleTap4, Buttons.None, 15)]
        [TestCase(Redeemer.AirBackDash, "AirBDash", MoveCategory.Movement, Posture.Airborne, false, Motion.DoubleTap4, Buttons.None, 15)]
        [TestCase(Redeemer.AirForwardDash, "AirFDash", MoveCategory.Movement, Posture.Airborne, false, Motion.DoubleTap6, Buttons.None, 15)]
        public void MoveDefinitions(short id, string name, MoveCategory category, Posture posture, bool followUp, Motion motion, Buttons buttons, int score)
        {
            ref var move = ref Def(id);
            Assert.AreEqual(name, move.Name.ToString());
            Assert.AreEqual(id, _set.Value.IndexOf(MoveNames.Hash(name)));
            Assert.AreEqual((category, MoveCommit.Active, posture, followUp, StunGate.NotStunned), (move.Category, move.Commit, move.Posture, move.FollowUp, move.StunGate));
            Assert.AreEqual(1, move.Inputs.Length);
            ref var entry = ref move.Inputs[0];
            Assert.AreEqual(1, entry.Conditions.Length);
            Assert.AreEqual((motion, buttons, score), (entry.Conditions[0].Motion, entry.Conditions[0].Buttons, entry.Score));
            Assert.AreEqual(id is Redeemer.AirBackDash or Redeemer.AirForwardDash, move.NeedsAirAction);
        }

        [TestCase(CommonMove.Stand, MoveCategory.Neutral, MoveCommit.Neutral, Posture.Standing, Motion.None)]
        [TestCase(CommonMove.ForwardWalk, MoveCategory.Movement, MoveCommit.Neutral, Posture.Standing, Motion.Held6)]
        [TestCase(CommonMove.BackWalk, MoveCategory.Movement, MoveCommit.Neutral, Posture.Standing, Motion.Held4)]
        [TestCase(CommonMove.StandToCrouch, MoveCategory.Movement, MoveCommit.Neutral, Posture.Standing, Motion.HeldAnyDown)]
        [TestCase(CommonMove.Crouch, MoveCategory.Neutral, MoveCommit.Neutral, Posture.Crouching, Motion.HeldAnyDown)]
        [TestCase(CommonMove.CrouchToStand, MoveCategory.Movement, MoveCommit.Neutral, Posture.Crouching, Motion.DisallowAnyDown)]
        [TestCase(CommonMove.JumpPre, MoveCategory.Movement, MoveCommit.Active, Posture.Standing, Motion.HeldAnyUp)]
        [TestCase(CommonMove.Jump, MoveCategory.Movement, MoveCommit.Neutral, Posture.Airborne, Motion.None)]
        public void CommonMoveDefinitions(CommonMove slot, MoveCategory category, MoveCommit commit, Posture posture, Motion motion)
        {
            ref var move = ref Def((short)slot);
            Assert.AreEqual((category, commit, posture), (move.Category, move.Commit, move.Posture));
            Assert.AreEqual(motion, move.Inputs[0].Conditions[0].Motion);
            Assert.AreEqual(Buttons.None, move.Inputs[0].Conditions[0].Buttons);
        }

        [TestCase(CommonMove.JumpLand)]
        [TestCase(CommonMove.Hitstun)]
        [TestCase(CommonMove.Blockstun)]
        public void MovesStartedOnlyByReactionsHaveNoInput(CommonMove slot) => Assert.AreEqual(0, Def((short)slot).Inputs.Length);

        [Test]
        public void CancelLists()
        {
            Assert.AreEqual(new short[] { Redeemer.ForwardRun, Redeemer.LightPunch, Redeemer.Sweep, Redeemer.Crush, Redeemer.Bash, Redeemer.KneeTap, Redeemer.CrownBreaker, Redeemer.Bulwark, Redeemer.WideHook }, Def(Redeemer.LightPunch).Gatlings.ToArray());
            Assert.AreEqual(new[] { Redeemer.Rekka2 }, Def(Redeemer.Rekka1).Gatlings.ToArray());
            Assert.AreEqual(new[] { Redeemer.Rekka3 }, Def(Redeemer.Rekka2).Gatlings.ToArray());
            Assert.AreEqual(0, Def(Redeemer.Rekka3).Gatlings.Length);
            for (var id = 0; id < _set.Value.Moves.Length; id++) Assert.AreEqual(0, _set.Value.Moves[id].WhiffCancels.Length);
        }

        [Test]
        public void Stats()
        {
            var s = Redeemer.Stats;
            Assert.AreEqual((500f, 4.5f, 200f, 3.5f, 200f), (s.MaxHealth, s.ForwardWalkSpeed, s.ForwardWalkAcceleration, s.BackWalkSpeed, s.BackWalkAcceleration));
            Assert.AreEqual((7.5f, 10f, 200f, 4.5f, 1.8f), (s.ForwardDashSpeed, s.ForwardDashInitialSpeed, s.ForwardDashAcceleration, s.BackDashSpeed, s.BackDashJump));
            Assert.AreEqual((11f, 0.9f, 12, 4, 5f, 10), (s.AirForwardDashSpeed, s.AirForwardDashDecay, s.AirForwardDashTicks, s.AirForwardDashBurstTicks, s.AirBackDashSpeed, s.AirBackDashTicks));
            Assert.AreEqual((6.5f, 4.65f, 3.5f, 9.81f, 35f, 2f), (s.JumpHeight, s.ForwardJumpDistance, s.BackJumpDistance, s.Gravity, s.GroundFriction, s.AirFriction));
            Assert.AreEqual((1, 0.5f, 2f), (s.MaxAirActions, s.BodyHalfWidth, s.BodyHeight));
        }
    }
}
