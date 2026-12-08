using UnityEngine;

namespace IdleEras.World
{
    /// <summary>
    /// Flat-top hex grid. Each column is a straight vertical stack.
    /// Odd columns sit half a row lower. 400 by 200 is twenty times finer than the old 20 by 10
    /// overview, so a fully zoomed-out keyed sheet shows small hexes. SlippyMap holds the five zoom layers.
    /// </summary>
    public static class HexCoord
    {
        public const int Columns = 400;
        public const int Rows = 200;

        public static int Index(int column, int row)
        {
            return row * Columns + column;
        }

        public static int Mod(int value, int size)
        {
            int remainder = value % size;
            return remainder < 0 ? remainder + size : remainder;
        }

        public static Vector2 Center(int column, int row, int textureWidth, int textureHeight)
        {
            float columnSpacing = textureWidth / (float)Columns;
            float rowSpacing = textureHeight / (float)Rows;
            float x = (column + 0.5f) * columnSpacing;
            float yFromTop = (row + 0.5f) * rowSpacing;
            if ((column & 1) == 1)
                yFromTop += rowSpacing * 0.5f;
            if (yFromTop >= textureHeight)
                yFromTop -= textureHeight;
            return new Vector2(x, yFromTop);
        }

        public static void Nearest(float x, float yFromTop, int textureWidth, int textureHeight, out int column, out int row)
        {
            column = 0;
            row = 0;
            float best = float.MaxValue;
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Columns; c++)
                {
                    Vector2 center = Center(c, r, textureWidth, textureHeight);
                    float dx = Mathf.Abs(x - center.x);
                    dx = Mathf.Min(dx, textureWidth - dx);
                    float dy = Mathf.Abs(yFromTop - center.y);
                    dy = Mathf.Min(dy, textureHeight - dy);
                    float distance = dx * dx + dy * dy;
                    if (distance < best)
                    {
                        best = distance;
                        column = c;
                        row = r;
                    }
                }
            }
        }

        public static void NeighborColumns(int column, int row, int[] into)
        {
            into[0] = Mod(column + 1, Columns);
            into[1] = Mod(column + 1, Columns);
            into[2] = column;
            into[3] = Mod(column - 1, Columns);
            into[4] = Mod(column - 1, Columns);
            into[5] = column;
        }

        public static bool IsNeighbor(int fromColumn, int fromRow, int toColumn, int toRow)
        {
            int[] columns = new int[6];
            int[] rows = new int[6];
            NeighborColumns(fromColumn, fromRow, columns);
            NeighborRows(fromColumn, fromRow, rows);
            int column = Mod(toColumn, Columns);
            int row = Mod(toRow, Rows);
            for (int i = 0; i < 6; i++)
            {
                if (columns[i] == column && rows[i] == row)
                    return true;
            }

            return false;
        }

        public static void NeighborRows(int column, int row, int[] into)
        {
            bool odd = (column & 1) == 1;
            if (!odd)
            {
                into[0] = row;
                into[1] = Mod(row - 1, Rows);
                into[2] = Mod(row - 1, Rows);
                into[3] = Mod(row - 1, Rows);
                into[4] = row;
                into[5] = Mod(row + 1, Rows);
                return;
            }

            into[0] = Mod(row + 1, Rows);
            into[1] = row;
            into[2] = Mod(row - 1, Rows);
            into[3] = row;
            into[4] = Mod(row + 1, Rows);
            into[5] = Mod(row + 1, Rows);
        }
    }
}
