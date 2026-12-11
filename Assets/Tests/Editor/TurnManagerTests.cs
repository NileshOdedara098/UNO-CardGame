using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace UNOCardGame.Tests.EditMode
{
    public class TurnManagerTests
    {
        private GameObject turnManagerGo;
        private TurnManager turnManager;

        [SetUp]
        public void SetUp()
        {
            turnManagerGo = new GameObject("TestTurnManager");
            turnManager = turnManagerGo.AddComponent<TurnManager>();
        }

        [TearDown]
        public void TearDown()
        {
            if (turnManagerGo != null)
            {
                Object.DestroyImmediate(turnManagerGo);
            }
        }

        private static List<IPlayer> CreatePlayers(int count)
        {
            var list = new List<IPlayer>(count);
            for (int i = 0; i < count; i++)
            {
                list.Add(i == 0 ? (IPlayer)new HumanPlayer("You") : new AiPlayer($"AI Player {i}"));
            }
            return list;
        }

        [Test]
        public void Initialize_NullOrEmptyList_HandlesSafely()
        {
            Assert.DoesNotThrow(() => turnManager.Initialize(null));
            Assert.IsNull(turnManager.GetCurrentPlayer());
            Assert.IsNull(turnManager.GetNextPlayer());
            Assert.DoesNotThrow(() => turnManager.NextTurn());
            Assert.DoesNotThrow(() => turnManager.StartGame());

            Assert.DoesNotThrow(() => turnManager.Initialize(new List<IPlayer>()));
            Assert.IsNull(turnManager.GetCurrentPlayer());
            Assert.IsNull(turnManager.GetNextPlayer());
            Assert.DoesNotThrow(() => turnManager.NextTurn());
        }

        [Test]
        public void Initialize_ResetsIndexAndDirection()
        {
            var players = CreatePlayers(4);
            turnManager.Initialize(players);
            turnManager.NextTurn();
            turnManager.ReverseDirection();

            Assert.AreEqual(1, turnManager.CurrentPlayerIndex);
            Assert.IsTrue(turnManager.IsReverseDirection);

            turnManager.Initialize(players);

            Assert.AreEqual(0, turnManager.CurrentPlayerIndex);
            Assert.IsFalse(turnManager.IsReverseDirection);
            Assert.AreSame(players[0], turnManager.GetCurrentPlayer());
        }

        [Test]
        public void NextTurn_TwoPlayers_ForwardAndReversedWrapCorrectly()
        {
            var players = CreatePlayers(2);
            turnManager.Initialize(players);

            Assert.AreSame(players[0], turnManager.GetCurrentPlayer());
            turnManager.NextTurn();
            Assert.AreSame(players[1], turnManager.GetCurrentPlayer());
            turnManager.NextTurn();
            Assert.AreSame(players[0], turnManager.GetCurrentPlayer());

            turnManager.ReverseDirection();
            Assert.IsTrue(turnManager.IsReverseDirection);

            turnManager.NextTurn();
            Assert.AreSame(players[1], turnManager.GetCurrentPlayer());
            turnManager.NextTurn();
            Assert.AreSame(players[0], turnManager.GetCurrentPlayer());
        }

        [Test]
        public void NextTurn_SixPlayers_ForwardWrapsAround()
        {
            var players = CreatePlayers(6);
            turnManager.Initialize(players);

            for (int i = 0; i < 6; i++)
            {
                Assert.AreSame(players[i], turnManager.GetCurrentPlayer());
                turnManager.NextTurn();
            }

            Assert.AreEqual(0, turnManager.CurrentPlayerIndex);
            Assert.AreSame(players[0], turnManager.GetCurrentPlayer());
        }

        [Test]
        public void ReverseDirection_SixPlayers_WrapsBackwardAndRestoresForward()
        {
            var players = CreatePlayers(6);
            turnManager.Initialize(players);

            turnManager.ReverseDirection();
            Assert.IsTrue(turnManager.IsReverseDirection);

            turnManager.NextTurn();
            Assert.AreEqual(5, turnManager.CurrentPlayerIndex);
            Assert.AreSame(players[5], turnManager.GetCurrentPlayer());

            turnManager.NextTurn();
            Assert.AreEqual(4, turnManager.CurrentPlayerIndex);

            turnManager.ReverseDirection();
            Assert.IsFalse(turnManager.IsReverseDirection);

            turnManager.NextTurn();
            Assert.AreEqual(5, turnManager.CurrentPlayerIndex);
            turnManager.NextTurn();
            Assert.AreEqual(0, turnManager.CurrentPlayerIndex);
        }

        [Test]
        public void GetNextPlayer_ForwardAndReversed_PeeksWithoutMutatingIndex()
        {
            var players = CreatePlayers(6);
            turnManager.Initialize(players);

            // Forward from 0 -> 1
            Assert.AreSame(players[1], turnManager.GetNextPlayer());
            Assert.AreEqual(0, turnManager.CurrentPlayerIndex);

            // Reversed from 0 -> 5
            turnManager.ReverseDirection();
            Assert.AreSame(players[5], turnManager.GetNextPlayer());
            Assert.AreEqual(0, turnManager.CurrentPlayerIndex);

            // Advance to 5, forward from 5 -> 0
            turnManager.ReverseDirection();
            for (int i = 0; i < 5; i++) turnManager.NextTurn();
            Assert.AreEqual(5, turnManager.CurrentPlayerIndex);
            Assert.AreSame(players[0], turnManager.GetNextPlayer());

            // Reversed from 5 -> 4
            turnManager.ReverseDirection();
            Assert.AreSame(players[4], turnManager.GetNextPlayer());
            Assert.AreEqual(5, turnManager.CurrentPlayerIndex);
        }
    }
}
