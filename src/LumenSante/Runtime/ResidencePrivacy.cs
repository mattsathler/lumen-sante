namespace LumenSante.Runtime
{
    internal static class ResidencePrivacy
    {
        internal static bool CanRemove(int residence, int playerInterior, int pedInterior,
            bool ambient, bool player, bool protectedPed)
        {
            return residence > 0 && playerInterior == residence && pedInterior == residence &&
                ambient && !player && !protectedPed;
        }
    }
}
