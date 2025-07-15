using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

public class UNOCardDataGenerator : EditorWindow
{
    private DefaultAsset targetFolder;
    private GameObject cardPrefab;
    private CardDatabase cardDatabase;

    // Changed from Texture2D to Sprite
    [Header("Background Sprites")]
    [SerializeField] private Sprite redBackgroundSprite;
    [SerializeField] private Sprite greenBackgroundSprite;
    [SerializeField] private Sprite blueBackgroundSprite;
    [SerializeField] private Sprite yellowBackgroundSprite;
    [SerializeField] private Sprite wildBackgroundSprite;
    [SerializeField] private Sprite wildDrawFourBackgroundSprite;

    private Vector2 scrollPosition;
    private readonly string[] colors = { "Red", "Green", "Blue", "Yellow" };

    [MenuItem("Window/UNO Card Generator")]
    public static void ShowWindow()
    {
        GetWindow<UNOCardDataGenerator>("UNO Card Generator");
    }

    void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        targetFolder = (DefaultAsset)EditorGUILayout.ObjectField("Target Folder", targetFolder, typeof(DefaultAsset), false);
        if (targetFolder != null && !AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(targetFolder)))
        {
            EditorGUILayout.HelpBox("Selected object is not a valid folder.", MessageType.Error);
        }

        cardPrefab = (GameObject)EditorGUILayout.ObjectField("Card Prefab", cardPrefab, typeof(GameObject), false);
        cardDatabase = (CardDatabase)EditorGUILayout.ObjectField("Card Database (Optional)", cardDatabase, typeof(CardDatabase), false);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Background Sprites", EditorStyles.boldLabel);
        redBackgroundSprite = (Sprite)EditorGUILayout.ObjectField("Red Background", redBackgroundSprite, typeof(Sprite), false);
        greenBackgroundSprite = (Sprite)EditorGUILayout.ObjectField("Green Background", greenBackgroundSprite, typeof(Sprite), false);
        blueBackgroundSprite = (Sprite)EditorGUILayout.ObjectField("Blue Background", blueBackgroundSprite, typeof(Sprite), false);
        yellowBackgroundSprite = (Sprite)EditorGUILayout.ObjectField("Yellow Background", yellowBackgroundSprite, typeof(Sprite), false);
        wildBackgroundSprite = (Sprite)EditorGUILayout.ObjectField("Wild Background", wildBackgroundSprite, typeof(Sprite), false);
        wildDrawFourBackgroundSprite = (Sprite)EditorGUILayout.ObjectField("Wild Draw Four Background", wildDrawFourBackgroundSprite, typeof(Sprite), false);

        EditorGUILayout.Space();
        if (GUILayout.Button("Generate Card Assets"))
        {
            GenerateCards();
        }

        EditorGUILayout.EndScrollView();
    }

    void GenerateCards()
    {
        if (targetFolder == null)
        {
            Debug.LogError("Target folder is not assigned!");
            return;
        }

        string folderPath = AssetDatabase.GetAssetPath(targetFolder);
        List<CardData_UNO> generatedCards = new List<CardData_UNO>();

        // Generate colored cards (0-9, Skip, Reverse, DrawTwo)
        foreach (string color in colors)
        {
            Sprite bgSprite = GetColorSprite(color);
            if (bgSprite == null)
            {
                Debug.LogWarning($"Missing background sprite for {color} cards");
                continue;
            }

            // Number cards (0-9)
            for (int number = 0; number <= 9; number++)
            {
                int copies = number == 0 ? 1 : 2;
                for (int copy = 0; copy < copies; copy++)
                {
                    generatedCards.Add(CreateCardAsset(
                        folderPath,
                        color,
                        number,
                        bgSprite,
                        $"{color}_{number}_{copy}"
                    ));
                }
            }

            // Action cards (Skip, Reverse, DrawTwo)
            for (int actionType = 10; actionType <= 12; actionType++)
            {
                for (int copy = 0; copy < 2; copy++)
                {
                    generatedCards.Add(CreateCardAsset(
                        folderPath,
                        color,
                        actionType,
                        bgSprite,
                        $"{color}_{actionType}_{copy}"
                    ));
                }
            }
        }

        // Generate Wild cards
        if (wildBackgroundSprite != null)
        {
            for (int i = 0; i < 4; i++)
            {
                generatedCards.Add(CreateCardAsset(
                    folderPath,
                    "Wild",
                    13,
                    wildBackgroundSprite,
                    $"Wild_{i}"
                ));
            }
        }

        // Generate Wild Draw Four cards
        if (wildDrawFourBackgroundSprite != null)
        {
            for (int i = 0; i < 4; i++)
            {
                generatedCards.Add(CreateCardAsset(
                    folderPath,
                    "Wild",
                    14,
                    wildDrawFourBackgroundSprite,
                    $"WildDrawFour_{i}"
                ));
            }
        }

        // Update card database if assigned
        if (cardDatabase != null)
        {
            cardDatabase.cardData = generatedCards;
            EditorUtility.SetDirty(cardDatabase);
            Debug.Log("Card database updated with generated cards.");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Successfully generated {generatedCards.Count} UNO card assets.");
    }

    Sprite GetColorSprite(string color)
    {
        return color switch
        {
            "Red" => redBackgroundSprite,
            "Green" => greenBackgroundSprite,
            "Blue" => blueBackgroundSprite,
            "Yellow" => yellowBackgroundSprite,
            _ => null
        };
    }

    CardData_UNO CreateCardAsset(string folderPath, string color, int number, Sprite sprite, string fileName)
    {
        CardData_UNO card = ScriptableObject.CreateInstance<CardData_UNO>();
        card.number = number;
        card.color = color;
        card.prefab = cardPrefab;
        card.sprite = sprite;

        // Set color tint based on card color
        card.colorTint = GetColorTint(color);

        string path = Path.Combine(folderPath, $"{fileName}.asset");
        AssetDatabase.CreateAsset(card, path);
        return card;
    }

    // Helper to determine color tint
    Color GetColorTint(string color)
    {
        return color switch
        {
            "Red" => Colors.FromHex("FF5555"),
            "Green" => Colors.FromHex("55AA55"),
            "Blue" => Colors.FromHex("5555FD"),
            "Yellow" => Colors.FromHex("FFAA00"),
            _ => Color.white // Wild cards use white tint
        };
    }

}