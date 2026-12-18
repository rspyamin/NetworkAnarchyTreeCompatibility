namespace NetworkAnarchyTreeCompatibility
{
    internal static class CollisionPolicy
    {
        internal static bool RunOverlap(bool collisionEnabled, int treeCheckDepth)
        {
            return collisionEnabled || treeCheckDepth > 0;
        }

        internal static bool RecheckTree(bool treeAnarchy, bool networkTool, bool individualAnarchy)
        {
            return !treeAnarchy && networkTool && individualAnarchy;
        }
    }
}
