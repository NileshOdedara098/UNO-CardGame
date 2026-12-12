using UnityEngine;

[CreateAssetMenu(fileName = "CardData_UNO", menuName = "Card Data UNO")]
public class CardData_UNO : ScriptableObject
{
    public int number;
    public string color;    
    public Sprite sprite;    
    public Color colorTint;    
    
    public CardType_UNO Type => Card.InferTypeFromNumber(number);
    
    public string CornerDisplay
    {
        get
        {
            return Type switch
            {
                CardType_UNO.Number => number.ToString(),                                
                CardType_UNO.DrawTwo => "+2",                
                CardType_UNO.Wild_DrawFour => "+4",
                _ => ""
            };
        }
    }
}