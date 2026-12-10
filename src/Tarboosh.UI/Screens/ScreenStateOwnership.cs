namespace Tarboosh.UI;

/// <summary>Determines who releases document state after its logical tab lifetime ends.</summary>
public enum ScreenStateOwnership
{
    /// <summary>The library owns and disposes the state when it is no longer open or retained.</summary>
    Library,

    /// <summary>The consumer owns the state; the library never disposes it.</summary>
    Consumer
}
