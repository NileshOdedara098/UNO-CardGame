// PlayerFactory.cs
using System;

public static class PlayerFactory
{
    public static IPlayer CreatePlayer(PlayerType type, string name) // Changed to IPlayer
    {
        return type switch
        {
            PlayerType.Human => new HumanPlayer(name),
            PlayerType.AI => new AiPlayer(name),
            _ => throw new ArgumentException("Invalid player type")
        };
    }
}

public enum PlayerType { Human, AI }