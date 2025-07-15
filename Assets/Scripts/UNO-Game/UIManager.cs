using UnityEngine;
using TMPro; 
using UnityEngine.UI; 

public class UIManager : MonoBehaviour
{    
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Transform playerHandContentHolder;
    [SerializeField] private Image discardPileImage; 
    [SerializeField] private GameObject wildColorChooserPanel;
    [SerializeField] private Button[] wildColorButtons;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text winnerNameText;    
    [SerializeField] private CardManager cardManager;
    private Card pendingWildCard;

    private bool humanPlayerMadeMove = false;
    public bool HasHumanPlayerMadeMove() => humanPlayerMadeMove;
    public void SetHumanPlayerMadeMove(bool status) => humanPlayerMadeMove = status;


    public void Initialize()
    {
        // Set up initial UI states, hide panels
        dialogueText.text = "Welcome to UNO!";
        wildColorChooserPanel.SetActive(false);
        pausePanel.SetActive(false);
        gameOverPanel.SetActive(false);

        // Add listeners to wild color buttons
        for (int i = 0; i < wildColorButtons.Length; i++)
        {
            int colorIndex = i; // Capture for lambda
            wildColorButtons[i].onClick.AddListener(() => OnWildColorChosen(colorIndex));
        }
        Debug.Log("UIManager Initialized.");
    }

    public void DisplayDialogue(string message)
    {
        dialogueText.text = message;
    }

    public void UpdatePlayerHandDisplay(IPlayer player)
    {
        // Clear existing cards from hand display
        foreach (Transform child in playerHandContentHolder)
        {
            Destroy(child.gameObject);
        }

        // Create new visual cards for each card in the player's hand
        float xOffset = 100f; // Adjust spacing
        for (int i = 0; i < player.Hand.Count; i++)
        {
            Card card = player.Hand[i];
            GameObject cardView = cardManager.CreateCardView(card, playerHandContentHolder);
            if (cardView != null)
            {
                cardView.transform.localPosition = new Vector3(i * xOffset, 0, 0); // Position cards
                // Add click listener to cardView if it's the human player's hand
                if (player is HumanPlayer)
                {
                    Button cardButton = cardView.GetComponentInChildren<Button>(); // Assuming cards have buttons
                    if (cardButton != null)
                    {
                        cardButton.onClick.RemoveAllListeners(); // Clear previous listeners
                        cardButton.onClick.AddListener(() => OnHumanPlayerCardClicked(card));
                    }
                }
            }
        }
    }

    public void UpdateDiscardPileDisplay(Card topCard)
    {
        // Update the visual of the discard pile to show the topCard
        if (topCard != null && discardPileImage != null)
        {
            // Get card data from database
            CardData_UNO data = GameManager.Instance.CardDB.GetCardData(topCard.Number, topCard.Color);

            if (data != null && data.sprite != null)
            {
                discardPileImage.sprite = data.sprite;
                // Set color tint
                Color colorTint = Color.white;
                switch (topCard.Color)
                {
                    case "Red": colorTint = Color.red; break;
                    case "Blue": colorTint = Color.blue; break;
                    case "Green": colorTint = Color.green; break;
                    case "Yellow": colorTint = Color.yellow; break;
                    default: colorTint = Color.white; break;
                }
                discardPileImage.color = colorTint;
            }
            else
            {
                Debug.LogWarning($"Couldn't find sprite for {topCard.Color} {topCard.Number}");
            }
        }
    }

    public void ShowWildColorChooser()
    {
        wildColorChooserPanel.SetActive(true);

        // Disable card interactions while color chooser is active
        foreach (Transform card in playerHandContentHolder)
        {
            Button button = card.GetComponentInChildren<Button>();
            if (button != null) button.interactable = false;
        }

        // Enable color buttons
        foreach (Button button in wildColorButtons)
        {
            button.interactable = true;
        }
    }

    private void OnWildColorChosen(int colorIndex)
    {
        string chosenColor = "";
        switch (colorIndex)
        {
            case 0: chosenColor = "Red"; break;
            case 1: chosenColor = "Blue"; break;
            case 2: chosenColor = "Green"; break;
            case 3: chosenColor = "Yellow"; break;
        }

        wildColorChooserPanel.SetActive(false);

        // Re-enable card interactions
        foreach (Transform card in playerHandContentHolder)
        {
            Button button = card.GetComponentInChildren<Button>();
            if (button != null) button.interactable = true;
        }

        if (pendingWildCard != null)
        {
            // Update card color and play
            pendingWildCard.ChangeColor(chosenColor);
            var currentPlayer = GameManager.Instance.GetTurnManager().GetCurrentPlayer() as HumanPlayer;
            if (currentPlayer != null)
            {
                currentPlayer.PlaySelectedCard(pendingWildCard);
                SetHumanPlayerMadeMove(true);
                UpdatePlayerHandDisplay(currentPlayer);
                UpdateDiscardPileDisplay(DeckManager.Instance.TopDiscardCard);
            }
            pendingWildCard = null;
        }
    }

    public void ShowPauseMenu(bool show)
    {
        pausePanel.SetActive(show);
    }

    public void DisplayGameOver(string winnerName)
    {
        gameOverPanel.SetActive(true);
        winnerNameText.text = $"{winnerName} wins!";
    }

    public void OnHumanPlayerCardClicked(Card card)
    {
        var currentPlayer = GameManager.Instance.GetTurnManager().GetCurrentPlayer() as HumanPlayer;
        if (currentPlayer == null) return;

        if (card.IsWild)
        {
            // Store card and show color selector
            pendingWildCard = card;
            ShowWildColorChooser();
        }
        else if (currentPlayer.CanPlayOn(DeckManager.Instance.TopDiscardCard))
        {
            currentPlayer.PlaySelectedCard(card);
            SetHumanPlayerMadeMove(true);
            UpdatePlayerHandDisplay(currentPlayer);
            UpdateDiscardPileDisplay(DeckManager.Instance.TopDiscardCard);
        }
    }

    public void OnDrawCardButtonClicked()
    {
        var currentPlayer = GameManager.Instance.GetTurnManager().GetCurrentPlayer() as HumanPlayer;
        currentPlayer?.DrawCardAction();
        SetHumanPlayerMadeMove(true);

        // Update UI immediately
        UpdatePlayerHandDisplay(currentPlayer);
    }
}