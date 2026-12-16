namespace Battleship.Model;

public enum Cell
{
    Empty, // пусто (или ещё не стреляли)
    Ship,  // часть корабля 
    Miss,  // выстрел мимо
    Hit    // попадание в корабль
}

public enum ShotResult
{
    Miss, 
    Hit,  
    Sunk  
}

public enum GameState
{
    Placing,   
    MyTurn,    
    EnemyTurn, 
    Over       
}

public enum ShipDirection
{
    Horizontal,
    Vertical
}
