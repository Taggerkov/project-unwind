using NUnit.Framework;
using Unwind.Data;
using static Unwind.App.GameEffect;

namespace Unwind.App.Tests
{
    public class GameFlowTests
    {
        static readonly CombatEncounterData Encounter = new() { Combatant0Name = "A", Combatant1Name = "B", StageName = "Stage" };

        static GameFlowState In(GamePhase phase) => new(phase);

        static GameTransition Reduce(GamePhase phase, GameFlowEvent flowEvent) => GameFlow.Reduce(In(phase), flowEvent);

        [Test]
        public void Start_ShowsTheMainMenuWithMenuMusic()
        {
            var next = Reduce(GamePhase.Boot, GameFlowEventKind.Started);
            Assert.That(next.State.Phase, Is.EqualTo(GamePhase.MainMenu));
            Assert.That(next.Effects, Is.EqualTo(new[] { PlayMenuMusic, ShowMainMenu }));
        }

        [Test]
        public void Play_FromTheMainMenu_ShowsCharacterSelect()
        {
            var next = Reduce(GamePhase.MainMenu, GameFlowEventKind.PlayRequested);
            Assert.That(next.State.Phase, Is.EqualTo(GamePhase.CharacterSelect));
            Assert.That(next.Effects, Is.EqualTo(new[] { PlayMenuMusic, ShowCharacterSelect }));
        }

        [Test]
        public void Quit_FromTheMainMenu_Quits()
        {
            var next = Reduce(GamePhase.MainMenu, GameFlowEventKind.QuitRequested);
            Assert.That(next.State.Phase, Is.EqualTo(GamePhase.Quitting));
            Assert.That(next.Effects, Is.EqualTo(new[] { Quit }));
        }

        [Test]
        public void ChosenEncounter_LoadsItsSession()
        {
            var next = Reduce(GamePhase.CharacterSelect, GameFlowEvent.Chosen(Encounter));
            Assert.That(next.State, Is.EqualTo(new GameFlowState(GamePhase.Loading, Encounter)));
            Assert.That(next.Effects, Is.EqualTo(new[] { LoadSession }));
        }

        [Test]
        public void ChosenEncounter_FromTheMainMenu_LoadsItsSession()
        {
            var next = Reduce(GamePhase.MainMenu, GameFlowEvent.Chosen(Encounter));
            Assert.That(next.State.Phase, Is.EqualTo(GamePhase.Loading));
            Assert.That(next.Effects, Is.EqualTo(new[] { LoadSession }));
        }

        [Test]
        public void LoadedSession_StartsTheMatchWithCombatMusicAndKeepsTheEncounter()
        {
            var next = GameFlow.Reduce(new GameFlowState(GamePhase.Loading, Encounter), GameFlowEventKind.SessionLoaded);
            Assert.That(next.State, Is.EqualTo(new GameFlowState(GamePhase.Combat, Encounter)));
            Assert.That(next.Effects, Is.EqualTo(new[] { PlayCombatMusic, StartMatch }));
        }

        [Test]
        public void FailedSession_ReturnsToTheMainMenu()
        {
            var next = Reduce(GamePhase.Loading, GameFlowEventKind.SessionFailed);
            Assert.That(next.State, Is.EqualTo(In(GamePhase.MainMenu)));
            Assert.That(next.Effects, Is.EqualTo(new[] { PlayMenuMusic, ShowMainMenu }));
        }

        [Test]
        public void MatchOver_EndsTheSessionAndReturnsToTheMainMenu()
        {
            var next = Reduce(GamePhase.Combat, GameFlowEventKind.MatchOver);
            Assert.That(next.State, Is.EqualTo(In(GamePhase.MainMenu)));
            Assert.That(next.Effects, Is.EqualTo(new[] { EndSession, PlayMenuMusic, ShowMainMenu }));
        }

        [Test]
        public void Play_DuringCombat_EndsTheSessionFirst()
        {
            var next = Reduce(GamePhase.Combat, GameFlowEventKind.PlayRequested);
            Assert.That(next.State.Phase, Is.EqualTo(GamePhase.CharacterSelect));
            Assert.That(next.Effects, Is.EqualTo(new[] { EndSession, PlayMenuMusic, ShowCharacterSelect }));
        }

        [Test]
        public void ChosenEncounter_DuringCombat_EndsTheSessionFirst()
        {
            var next = Reduce(GamePhase.Combat, GameFlowEvent.Chosen(Encounter));
            Assert.That(next.State, Is.EqualTo(new GameFlowState(GamePhase.Loading, Encounter)));
            Assert.That(next.Effects, Is.EqualTo(new[] { EndSession, LoadSession }));
        }

        [TestCase(GamePhase.Boot, GameFlowEventKind.PlayRequested)]
        [TestCase(GamePhase.MainMenu, GameFlowEventKind.Started)]
        [TestCase(GamePhase.MainMenu, GameFlowEventKind.SessionLoaded)]
        [TestCase(GamePhase.MainMenu, GameFlowEventKind.MatchOver)]
        [TestCase(GamePhase.CharacterSelect, GameFlowEventKind.PlayRequested)]
        [TestCase(GamePhase.CharacterSelect, GameFlowEventKind.QuitRequested)]
        [TestCase(GamePhase.Loading, GameFlowEventKind.PlayRequested)]
        [TestCase(GamePhase.Loading, GameFlowEventKind.EncounterChosen)]
        [TestCase(GamePhase.Loading, GameFlowEventKind.MatchOver)]
        [TestCase(GamePhase.Combat, GameFlowEventKind.QuitRequested)]
        [TestCase(GamePhase.Combat, GameFlowEventKind.SessionLoaded)]
        [TestCase(GamePhase.Quitting, GameFlowEventKind.PlayRequested)]
        public void EventOutOfPlace_ChangesNothing(GamePhase phase, GameFlowEventKind kind)
        {
            var next = Reduce(phase, kind);
            Assert.That(next.State, Is.EqualTo(In(phase)));
            Assert.That(next.Effects, Is.Empty);
        }

        [Test]
        public void FullLoop_ComesBackToTheMainMenu()
        {
            var state = GameFlowState.Initial;
            foreach (var flowEvent in new[]
            {
                (GameFlowEvent)GameFlowEventKind.Started, GameFlowEventKind.PlayRequested, GameFlowEvent.Chosen(Encounter),
                GameFlowEventKind.SessionLoaded, GameFlowEventKind.MatchOver,
            })
                state = GameFlow.Reduce(state, flowEvent).State;
            Assert.That(state, Is.EqualTo(In(GamePhase.MainMenu)));
        }

        [TestCase(GamePhase.MainMenu, "mainmenu")]
        [TestCase(GamePhase.CharacterSelect, "characterselect")]
        [TestCase(GamePhase.Combat, "combat")]
        [TestCase(GamePhase.Loading, null)]
        [TestCase(GamePhase.Boot, null)]
        [TestCase(GamePhase.Quitting, null)]
        public void ProclaimedName_KeepsThePreviousStateWhileLoading(GamePhase phase, string name) =>
            Assert.That(GameFlow.ProclaimedName(phase), Is.EqualTo(name));
    }
}
