using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class AiPlayerProfiles
{
    public GameObject AIPlayerProfileGO;
    public TMP_Text AIPlayerNamesTexts;
    public TMP_Text AIPlayerHandTexts;
}

public class UIManager : MonoBehaviour
{
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Transform playerHandContentHolder;

    [SerializeField] private Transform discardPileContainer;
    private GameObject currentDiscardCardView;

    [SerializeField] private GameObject wildColorChooserPanel;
    [SerializeField] private Button[] wildColorButtons;
    [SerializeField] private Canvas pausePanel;
    [SerializeField] private Canvas gameOverPanel;
    [SerializeField] private TMP_Text winnerNameText;

    [Header("AI Player UI")]
    public List<AiPlayerProfiles> aiPlayerProfiles = new List<AiPlayerProfiles>();

    private Card pendingWildCard;

    private bool humanPlayerMadeMove = false;
    public bool HasHumanPlayerMadeMove() => humanPlayerMadeMove;
    public void SetHumanPlayerMadeMove(bool status) => humanPlayerMadeMove = status;


    public void Initialize()
    {
        // Set up initial UI states, hide panels
        dialogueText.text = "Welcome to UNO!";
        wildColorChooserPanel.SetActive(false);
        pausePanel.enabled = false;
        gameOverPanel.enabled = false;

        // Add listeners to wild color buttons
        for (int i = 0; i < wildColorButtons.Length; i++)
        {
            wildColorButtons[i].onClick.AddListener(() => OnWildColorChosen(i));            
        }
        currentDiscardCardView = null;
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

        float xOffset = 50f; // Adjust spacing
        for (int i = 0; i < player.Hand.Count; i++)
        {
            Card card = player.Hand[i];
            GameObject cardView = CardManager.Instance.CreateCardView(card, playerHandContentHolder);
            if (cardView != null)
            {
                // Add visual indicator for playable cards
                bool isPlayable = player.CanPlayCard(card);
                Card_UI card_UI = cardView.GetComponent<Card_UI>();
                if (card_UI != null)
                {
                    card_UI.CardButtonRef.interactable = isPlayable;
                    // Add click listener to cardView if it's the human player's hand
                    if (player is HumanPlayer)
                    {
                        card_UI.CardButtonRef.onClick.RemoveAllListeners(); // Clear previous listeners
                        card_UI.CardButtonRef.onClick.AddListener(() => OnHumanPlayerCardClicked(card));
                    }
                    card_UI.CoverImageRef.enabled = !isPlayable;
                }
                cardView.transform.localPosition = new Vector3(i * xOffset, 0, 0); // Position cards                
            }
        }
    }

    public void UpdateDiscardPileDisplay(Card topCard)
    {
        if (topCard == null) return;

        // Keep a reference to the old card
        GameObject oldCard = currentDiscardCardView;
        currentDiscardCardView = CardManager.Instance.CreateCardView(topCard, discardPileContainer);
        if (currentDiscardCardView == null)
        {
            Debug.LogError($"[UIManager] Could not create CardView for {topCard.Color} {topCard.Number} {topCard.Type}");
            return;
        }

        // Animate the new one
        StartCoroutine(PlayDiscardAnimation(currentDiscardCardView));

        // Optionally destroy the old one after some delay
        if (oldCard != null)
        {
            Destroy(oldCard, 0.5f); // Wait for animation to finish
        }
    }


    private IEnumerator PlayDiscardAnimation(GameObject cardView)
    {
        // Example animation - scale from small to normal
        cardView.transform.localScale = Vector3.zero;
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            cardView.transform.localScale = Vector3.Lerp(
                Vector3.zero,
                Vector3.one,
                elapsed / duration
            );
            elapsed += Time.deltaTime;
            yield return null;
        }

        cardView.transform.localScale = Vector3.one;
    }

    public void ShowWildColorChooser()
    {

        // Disable card interactions while color chooser is active
        foreach (Transform card in playerHandContentHolder)
        {
            Card_UI card_UI = card.GetComponentInChildren<Card_UI>();
            if (card_UI != null)
                card_UI.CardButtonRef.interactable = false;
        }

        // Enable color buttons
        wildColorChooserPanel.SetActive(true);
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
            GameManager.Instance.ChangeColor(chosenColor);
            var currentPlayer = GameManager.Instance.GetTurnManager().GetCurrentPlayer() as HumanPlayer;
            if (currentPlayer != null)
            {
                currentPlayer.PlaySelectedCard(pendingWildCard);
                SetHumanPlayerMadeMove(true);
                UpdatePlayerHandDisplay(currentPlayer);
                UpdateDiscardPileDisplay(GameManager.Instance.GetDeckManager().TopDiscardCard);
            }
            pendingWildCard = null;
        }
    }

    public void ShowPauseMenu(bool show)
    {
        pausePanel.enabled = show;
    }

    public void DisplayGameOver(string winnerName)
    {
        gameOverPanel.enabled = true;
        winnerNameText.text = $"{winnerName} wins!";
    }

    public void OnHumanPlayerCardClicked(Card card)
    {
        var currentPlayer = GameManager.Instance.GetTurnManager().GetCurrentPlayer() as HumanPlayer;
        if (currentPlayer == null) return;

        if (card.IsWild)
        {
            pendingWildCard = card;
            ShowWildColorChooser();
        }
        else
        {
            currentPlayer.PlaySelectedCard(card);
            SetHumanPlayerMadeMove(true);
            UpdatePlayerHandDisplay(currentPlayer);
            UpdateDiscardPileDisplay(GameManager.Instance.GetDeckManager().TopDiscardCard);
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