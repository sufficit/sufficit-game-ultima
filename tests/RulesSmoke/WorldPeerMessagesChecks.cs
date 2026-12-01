using Ultima.Terrain;

internal static class WorldPeerMessagesChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("Rooms keep letters, digits, '_' and '-' up to 24 characters and fall back to the garden",
            WorldPeerMessages.Room("sala dos <amigos>!") == "saladosamigos" && WorldPeerMessages.Room(null) == "jardim" &&
            WorldPeerMessages.Room("!!!") == "jardim" && WorldPeerMessages.Room(new string('a', 30)).Length == 24);

        check("Player names drop controls and angle brackets, collapse spaces and keep 40 characters",
            WorldPeerMessages.Name("  Ana   <b>Maria\u0007\t ") == "Ana bMaria" && WorldPeerMessages.Name(null) == "" &&
            WorldPeerMessages.Name(new string('x', 50)).Length == 40 && WorldPeerMessages.RemoteName("<>") == "Jogador");

        check("Chat keeps 300 characters and offers are resent every 2.5 s for about a minute",
            WorldPeerMessages.Chat(new string('c', 310)).Length == 300 && WorldPeerMessages.Chat("oi") == "oi" &&
            WorldPeerMessages.OfferRetryMs * WorldPeerMessages.OfferRetryMax == 60000);
    }
}
