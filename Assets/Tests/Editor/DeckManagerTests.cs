using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace UNOCardGame.Tests.EditMode
{
    public class DeckManagerTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private DeckManager deckManager;

        [SetUp]
        public void SetUp()
        {
            var go = new GameObject("TestDeckManager");
            createdObjects.Add(go);
            deckManager = go.AddComponent<DeckManager>();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
            typeof(GameManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
        }

        private GameManager CreateGameManagerWithDatabase(int cardCount)
        {
            var gmGo = new GameObject("TestGameManager");
            createdObjects.Add(gmGo);
            var gm = gmGo.AddComponent<GameManager>();
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);

            var db = ScriptableObject.CreateInstance<CardDatabase>();
            createdObjects.Add(db);
            db.cardData = new List<CardData_UNO>();

            for (int i = 0; i < cardCount; i++)
            {
                var data = ScriptableObject.CreateInstance<CardData_UNO>();
                createdObjects.Add(data);
                data.number = i % 10;
                data.color = "Red";
                db.cardData.Add(data);
            }

            var field = typeof(GameManager).GetField("cardDatabase", BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(gm, db);
            return gm;
        }

        [Test]
        public void InitializeDeck_WithEnumerable_SetsDeckAndClearsDiscard()
        {
            deckManager.DiscardCard(new Card(1, "Red", CardType_UNO.Number));
            var initial = new[]
            {
                new Card(2, "Blue", CardType_UNO.Number),
                new Card(3, "Green", CardType_UNO.Number)
            };

            deckManager.InitializeDeck(initial);

            Assert.AreEqual(2, deckManager.Deck.Count);
            Assert.AreEqual(0, deckManager.DiscardPile.Count);
            Assert.IsNull(deckManager.TopDiscardCard);
        }

        [Test]
        public void InitializeDeck_WithNullEnumerable_CreatesEmptyDeck()
        {
            deckManager.InitializeDeck((IEnumerable<Card>)null);

            Assert.AreEqual(0, deckManager.Deck.Count);
            Assert.AreEqual(0, deckManager.DiscardPile.Count);
        }

        [Test]
        public void InitializeDeck_WithCardDatabase_PopulatesDeckAndClearsDiscard()
        {
            CreateGameManagerWithDatabase(12);
            deckManager.DiscardCard(new Card(9, "Yellow", CardType_UNO.Number));

            deckManager.InitializeDeck();

            Assert.AreEqual(12, deckManager.Deck.Count);
            Assert.AreEqual(0, deckManager.DiscardPile.Count);
        }

        [Test]
        public void InitializeDeck_WithoutGameManager_CreatesEmptyDeckSafely()
        {
            deckManager.InitializeDeck();

            Assert.AreEqual(0, deckManager.Deck.Count);
            Assert.AreEqual(0, deckManager.DiscardPile.Count);
        }

        [Test]
        public void DrawCard_ReturnsTopCardAndRemovesFromDeck()
        {
            var first = new Card(1, "Red", CardType_UNO.Number);
            var second = new Card(2, "Blue", CardType_UNO.Number);
            deckManager.InitializeDeck(new[] { first, second });

            var drawn = deckManager.DrawCard();

            Assert.AreSame(first, drawn);
            Assert.AreEqual(1, deckManager.Deck.Count);
            Assert.AreSame(second, deckManager.Deck[0]);
        }

        [Test]
        public void DiscardCard_AppendsCardAndIgnoresNull()
        {
            deckManager.DiscardCard(null);
            Assert.AreEqual(0, deckManager.DiscardPile.Count);
            Assert.IsNull(deckManager.TopDiscardCard);

            var first = new Card(4, "Green", CardType_UNO.Number);
            var top = new Card(8, "Yellow", CardType_UNO.Number);
            deckManager.DiscardCard(first);
            deckManager.DiscardCard(top);

            Assert.AreEqual(2, deckManager.DiscardPile.Count);
            Assert.AreSame(top, deckManager.TopDiscardCard);
        }

        [Test]
        public void ResetDeckFromDiscard_MovesAllExceptTopCardIntoDeck()
        {
            var c1 = new Card(1, "Red", CardType_UNO.Number);
            var c2 = new Card(2, "Blue", CardType_UNO.Number);
            var c3 = new Card(3, "Green", CardType_UNO.Number);
            var top = new Card(4, "Yellow", CardType_UNO.Number);

            deckManager.InitializeDeck(new Card[0]);
            deckManager.DiscardCard(c1);
            deckManager.DiscardCard(c2);
            deckManager.DiscardCard(c3);
            deckManager.DiscardCard(top);

            deckManager.ResetDeckFromDiscard();

            Assert.AreEqual(1, deckManager.DiscardPile.Count);
            Assert.AreSame(top, deckManager.TopDiscardCard);
            Assert.AreEqual(3, deckManager.Deck.Count);
            CollectionAssert.AreEquivalent(new[] { c1, c2, c3 }, deckManager.Deck);
            CollectionAssert.DoesNotContain(deckManager.Deck, top);
        }

        [Test]
        public void ResetDeckFromDiscard_WithOneOrZeroCards_LeavesPilesUnchanged()
        {
            deckManager.InitializeDeck(new Card[0]);
            Assert.DoesNotThrow(() => deckManager.ResetDeckFromDiscard());
            Assert.AreEqual(0, deckManager.Deck.Count);
            Assert.AreEqual(0, deckManager.DiscardPile.Count);

            var onlyCard = new Card(7, "Red", CardType_UNO.Number);
            deckManager.DiscardCard(onlyCard);

            Assert.DoesNotThrow(() => deckManager.ResetDeckFromDiscard());
            Assert.AreEqual(0, deckManager.Deck.Count);
            Assert.AreEqual(1, deckManager.DiscardPile.Count);
            Assert.AreSame(onlyCard, deckManager.TopDiscardCard);
        }

        [Test]
        public void DrawCard_WhenDeckEmpty_ReshufflesDiscardPreservingTopCard()
        {
            var c1 = new Card(1, "Red", CardType_UNO.Number);
            var c2 = new Card(2, "Blue", CardType_UNO.Number);
            var top = new Card(3, "Green", CardType_UNO.Number);

            deckManager.InitializeDeck(new Card[0]);
            deckManager.DiscardCard(c1);
            deckManager.DiscardCard(c2);
            deckManager.DiscardCard(top);

            Card drawn = deckManager.DrawCard();

            Assert.IsNotNull(drawn);
            Assert.AreNotSame(top, drawn);
            Assert.AreSame(top, deckManager.TopDiscardCard);
            Assert.AreEqual(1, deckManager.DiscardPile.Count);
            Assert.AreEqual(1, deckManager.Deck.Count);
        }

        [Test]
        public void DrawCard_WhenDeckEmptyAndDiscardHasAtMostOneCard_ReturnsNull()
        {
            deckManager.InitializeDeck(new Card[0]);
            deckManager.DiscardCard(new Card(5, "Red", CardType_UNO.Number));

            Assert.IsNull(deckManager.DrawCard());
            Assert.AreEqual(1, deckManager.DiscardPile.Count);
        }

        [Test]
        public void ClearPiles_ClearsDeckAndDiscard()
        {
            deckManager.InitializeDeck(new[] { new Card(1, "Red", CardType_UNO.Number) });
            deckManager.DiscardCard(new Card(2, "Blue", CardType_UNO.Number));

            deckManager.ClearPiles();

            Assert.AreEqual(0, deckManager.Deck.Count);
            Assert.AreEqual(0, deckManager.DiscardPile.Count);
        }
    }
}
