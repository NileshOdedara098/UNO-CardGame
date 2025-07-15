using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random; // Clarify Random usage

public class Menu : MonoBehaviour
{
    [SerializeField] public RectTransform canvasTransform;
    public GameObject setupCan;
    public Toggle[] aiPlayerToggles; // Using Toggle array for cleaner access  

    private float scrollTimer = 0;
    private const float SCROLL_SPEED = 0.5f; // Adjust as needed   
    [SerializeField] float xOffset = -150f; // Horizontal offset between cards
    [SerializeField] int minAmountOfCard = 6;
    private float cardWidth; // Width of a single card
    private float scrollStartX; // Starting X position for cards    


    // Temporary list for scrolling card GameObjects - should ideally be managed by UIManager
    private List<RectTransform> scrollingCards = new List<RectTransform>();

    void Start()
    {
        // Initialize AI player toggles and get number of AI players
        foreach (Toggle toggle in aiPlayerToggles)
        {
            toggle.onValueChanged.AddListener(OnAIToggleChanged);
        }

        // Initialize UI for menu scrolling cards (moved from old methods)
        InitializeMenuCards();
    }

    void Update()
    {
        // Simple scrolling animation (can be moved to a dedicated MenuAnimator)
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
        List<Card> tempCards = CardManager.Instance.cardDatabase.CreateFullDeck();
        Shuffle(tempCards);

        if (tempCards.Count == 0) return;

        // Create first card to measure width
        RectTransform sampleCard = CardManager.Instance.CreateCardView(
            tempCards[0],
            canvasTransform
        ).GetComponent<RectTransform>();

        cardWidth = sampleCard.rect.width;
        Destroy(sampleCard.gameObject); // Remove temporary card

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

    public void OnAIToggleChanged(bool isOn)
    {
        // This method can be used to update the number of AI players in the GameManager setup.
        // GameManager will read the state of these toggles when starting the game.
    }

    public void StartGameButton()
    {
        // Get the number of AI players from the toggles
        int numberOfAI = 0;
        foreach (Toggle toggle in aiPlayerToggles)
        {
            if (toggle.isOn)
            {
                // Assuming toggles are ordered: 1 AI, 2 AI, etc.
                // Or associate toggle with a specific count in the inspector
                numberOfAI = int.Parse(toggle.name.Replace("AIToggle", "")); // Example: Toggle named "AIToggle3"
                break;
            }
        }

        // Disable menu setup canvas
        setupCan.SetActive(false);

        // Start the game via GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartGame(numberOfAI);
        }
        else
        {
            Debug.LogError("GameManager.Instance is null. Cannot start game.");
        }
    }
}