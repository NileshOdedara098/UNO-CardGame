using UnityEngine;

[CreateAssetMenu(fileName = "CardData_UNO", menuName = "Card Data UNO")]
public class CardData_UNO : ScriptableObject
{
    public int number;
    public string color;
    public GameObject prefab;
    public Sprite sprite;    
    public Color colorTint;    
    
    public CardType_UNO Type
    {
        get
        {
            return number switch
            {
                10 => CardType_UNO.Skip,
                11 => CardType_UNO.Reverse,
                12 => CardType_UNO.Wild_DrawTwo,
                13 => CardType_UNO.Wild_ColorChange,
                14 => CardType_UNO.Wild_DrawFour,
                _ => CardType_UNO.Number
            };
        }
    }
    
    public string CornerDisplay
    {
        get
        {
            return Type switch
            {
                CardType_UNO.Number => number.ToString(),                                
                CardType_UNO.Wild_DrawTwo => "+2",                
                CardType_UNO.Wild_DrawFour => "+4",
                _ => ""
            };
        }
    }
}