using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class Menu : MonoBehaviour
{
    [SerializeField] public RectTransform canvasTransform;
    public Toggle[] aiPlayerToggles;

    private float scrollTimer = 0;
    private const float SCROLL_SPEED = 0.5f;
    [SerializeField] float xOffset = -150f;
    [SerializeField] int minAmountOfCard = 6;
    private float cardWidth;
    private float scrollStartX;
    private List<RectTransform> scrollingCards = new List<RectTransform>();

    [SerializeField] private Canvas MainMenuUIRef;
    [SerializeField] private Canvas AISelectionUIRef;
    [SerializeField] private Canvas GameplayUIRef;

    void Start()
    {
        InitializeMenuCards();
    }

    void Update()
    {
        scrollTimer += Time.deltaTime;
        if (scrollTimer >= SCROLL_SPEED)
        {
            ScrollMenuCards();
            scrollTimer = 0;
        }
    }

    private void InitializeMenuCards()
    {
        // Clear existing cards
        foreach (RectTransform cardObj in scrollingCards)
        {
            Destroy(cardObj.gameObject);
        }
        scrollingCards.Clear();

        // Create and measure a sample card
        List<Card> tempCards = GameManager.Instance.CardDB.CreateFullDeck();
        Shuffle(tempCards);

        if (tempCards.Count == 0) return;

        // Create first card to measure width
        RectTransform sampleCard = CardManager.Instance.CreateCardView(
            tempCards[0],
            canvasTransform
        ).GetComponent<RectTransform>();

        cardWidth = sampleCard.rect.width;
        Destroy(sampleCard.gameObject);

        // Calculate starting position (left edge + half card width)
        scrollStartX = -canvasTransform.rect.width / 2 + cardWidth / 2;

        // Create visible cards
        for (int i = 0; i < Mathf.Min(minAmountOfCard, tempCards.Count); i++)
        {
            RectTransform cardView = CardManager.Instance.CreateCardView(
                tempCards[i],
                canvasTransform
            ).GetComponent<RectTransform>();

            if (cardView != null)
            {
                // Position card based on canvas width
                cardView.anchoredPosition = new Vector2(
                    scrollStartX + (i * xOffset),
                    0f
                );
                scrollingCards.Add(cardView);
            }
        }
    }

    private void Shuffle<T>(List<T> list)
    {
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = Random.Range(0, n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }

    private void ScrollMenuCards()
    {
        if (scrollingCards.Count == 0) return;

        // Move last card to front for rightward scrolling
        RectTransform lastCard = scrollingCards[scrollingCards.Count - 1];
        scrollingCards.RemoveAt(scrollingCards.Count - 1);
        scrollingCards.Insert(0, lastCard);

        // Reposition all cards
        for (int i = 0; i < scrollingCards.Count; i++)
        {
            scrollingCards[i].anchoredPosition = new Vector2(
                scrollStartX + (i * xOffset),
                0f
            );
        }
    }

    public void OpenAIToggleUI()
    {
        MainMenuUIRef.enabled = false;
        AISelectionUIRef.enabled = true;
    }

    public void OpenMainMenuUI()
    {
        AISelectionUIRef.enabled = false;
        MainMenuUIRef.enabled = true;
    }

    public void StartGameButton()
    {
        int numberOfAI = 0;
        // Use toggle index instead of name parsing
        for (int i = 0; i < aiPlayerToggles.Length; i++)
        {
            if (aiPlayerToggles[i].isOn)
            {
                // +1 because index 0 = 1 AI, index 1 = 2 AI, etc.
                numberOfAI = i + 1;
                break;
            }
        }

        AISelectionUIRef.enabled = false;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartGame(numberOfAI);
            GameplayUIRef.enabled = true;
        }
        else
        {
            Debug.LogError("GameManager.Instance is null. Cannot start game.");
            // Optional: Re-enable menu if game can't start
            AISelectionUIRef.enabled = true;
        }
    }
}