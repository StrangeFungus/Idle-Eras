namespace IdleEras.World
{
    /// <summary>
    /// Five zoom layers for one world map. Layer 0 is the keyed sheet that exists today.
    /// Layers 1 through 4 double the resolution each step and have no art yet.
    /// The view can zoom to one twentieth so a hex can grow to the size of the old overview cell.
    /// </summary>
    public static class SlippyMap
    {
        public const int LayerCount = 5;
        public const float MinZoom = 1f / 20f;

        public static float ZoomForLayer(int layer)
        {
            if (layer < 0)
                layer = 0;
            if (layer >= LayerCount)
                layer = LayerCount - 1;
            return 1f / (1 << layer);
        }
    }
}
