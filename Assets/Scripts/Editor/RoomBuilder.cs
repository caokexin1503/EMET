using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EMET.EditorTools
{
    /// <summary>
    /// The study: S01 (320×180) centered; around it, tiles fill the 1x level's 1920×1080 following the art thread's mockup_1920x1080 rules:
    ///   wall panels above the floor line; window panes continue right and up from S01's window frame (5px mullions, horizontal period 48, vertical 96);
    ///   the window jamb extends upward; bookshelf modules run left from S01's bookcase edge and up from the floor line (worn versions mixed in far away and high up);
    ///   the floor extends left and right; below the floor is the hull band (beam → riveted plates → depths + ribs).
    /// Coordinates: S01's top-left corner is at world (S01Left, S01Top); the floor line (S01 row 146) is at world y = 0.
    /// In S01 coordinates the 1x canvas is x ∈ [-800, 1120), y ∈ [-640, 440) (same as mockup_1920x1080).
    /// </summary>
    public static class RoomBuilder
    {
        public const int PPU = 16;
        public const int FloorRow = 146;                     // S01 floor line
        public const float S01Left = -10f;                   // world units
        public const float S01Top = FloorRow / (float)PPU;   // 9.125
        public const int CanvasLeft = -800, CanvasRight = 1120, CanvasTop = -640, CanvasBottom = 440;

        /// <summary>S01 pixel coordinates (top-left origin, y down) → world coordinates.</summary>
        public static Vector2 World(float x, float yDown) => new Vector2(S01Left + x / PPU, S01Top - yDown / PPU);

        public static Rect CanvasWorld => Rect.MinMaxRect(
            World(CanvasLeft, 0).x, World(0, CanvasBottom).y, World(CanvasRight, 0).x, World(0, CanvasTop).y);

        static readonly string[] ShelfIds = { "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11" };
        static readonly string[] WornIds = { "01", "02", "03", "04" };
        static readonly HashSet<string> FloorOnly = new HashSet<string> { "09", "10" };   // ladder and cabinet doors only on the floor row
        static readonly Dictionary<string, float> Weight = new Dictionary<string, float>
        { ["01"] = 3, ["04"] = 3, ["06"] = 2.5f, ["11"] = 2.5f, ["03"] = 2, ["02"] = 2, ["07"] = 1.5f, ["08"] = 1.5f, ["05"] = 1, ["09"] = 2, ["10"] = 2 };

        public static GameObject Build(Transform parent, Sprite s01, int seed = 11)
        {
            var root = new GameObject("Room");
            root.transform.SetParent(parent, false);

            // S01 itself (pivot top-left)
            var study = new GameObject("S01_Study").AddComponent<SpriteRenderer>();
            study.transform.SetParent(root.transform, false);
            study.transform.position = World(0, 0);
            study.sprite = s01;
            study.sortingLayerName = "RoomWall";
            study.sortingOrder = 0;

            // 16px grid, origin = S01 top-left
            var grid = MakeGrid(root.transform, "Grid16", World(0, 0), new Vector3(1, 1, 0));
            var wall = MakeTilemap(grid, "Wall", -20);
            var window = MakeTilemap(grid, "Window", -15);
            // Floor / hull: grid shifted down 4px so row 148 lands on a grid line
            var gridLow = MakeGrid(root.transform, "Grid16_Floor", World(0, 148), new Vector3(1, 1, 0));
            var floor = MakeTilemap(gridLow, "Floor", -5);
            var hull = MakeTilemap(gridLow, "Hull", 5);          // covers the blank bottom 16 rows of S01
            // Bookshelves: one 48×64 cell, origin = bottom-left of the first shelf cell (S01 x=72, y=146)
            var gridShelf = MakeGrid(root.transform, "Grid48x64_Shelves", World(72, FloorRow), new Vector3(3, 4, 0));
            var shelves = MakeTilemap(gridShelf, "Bookshelves", -10);

            PaintWall(wall);
            PaintWindow(window, seed);
            PaintShelves(shelves, seed);
            PaintFloor(floor);
            PaintHull(hull, seed);
            Strips(root.transform);
            return root;
        }

        static Grid MakeGrid(Transform parent, string name, Vector2 origin, Vector3 cell)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = origin;
            var g = go.AddComponent<Grid>();
            g.cellSize = cell;
            return g;
        }

        static Tilemap MakeTilemap(Grid grid, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid.transform, false);
            var tm = go.AddComponent<Tilemap>();
            tm.tileAnchor = Vector3.zero;                    // sprite pivot at the bottom-left
            var r = go.AddComponent<TilemapRenderer>();
            r.sortingLayerName = "RoomWall";
            r.sortingOrder = order;
            r.mode = TilemapRenderer.Mode.Chunk;
            return tm;
        }

        // Cell (tx, ty): the cell whose top-left is at (tx*16, ty*16) in S01 coordinates → Unity cell (tx, -ty-1)
        static Vector3Int Cell(int tx, int ty) => new Vector3Int(tx, -ty - 1, 0);

        static void PaintWall(Tilemap tm)
        {
            var walls = new[] { EMETArtImport.LoadTile("Tile_Wall_01"), EMETArtImport.LoadTile("Tile_Wall_02") };
            if (walls[0] == null) return;
            for (int ty = CanvasTop / PPU; ty * PPU < FloorRow; ty++)
                for (int tx = CanvasLeft / PPU; tx < CanvasRight / PPU; tx++)
                {
                    // Leave the window area (right of the jamb, above the sill) empty: the glass is transparent and the starfield shows through
                    if (tx * PPU >= 128 && ty * PPU < 144) continue;
                    tm.SetTile(Cell(tx, ty), walls[Mod(tx + ty, 2)] ?? walls[0]);
                }
        }

        static void PaintWindow(Tilemap tm, int seed)
        {
            var cross = EMETArtImport.LoadTile("Tile_Window_bar_cross");
            if (cross == null) return;
            for (int ty = CanvasTop / PPU - 1; ty * PPU < 144; ty++)
                for (int tx = 128 / PPU; tx < CanvasRight / PPU; tx++)
                {
                    if (tx < 320 / PPU && ty >= 0) continue;     // S01 draws this itself
                    tm.SetTile(Cell(tx, ty), WindowTile(tx, ty, seed));
                }
        }

        /// <summary>Same as tile_at in ArtSource/work/_scripts/win2.py: vertical mullions x≡32 (mod 48), horizontal y≡48 (mod 96).</summary>
        static Tile WindowTile(int tx, int ty, int seed)
        {
            bool v = Mod(tx * 16, 48) == 32, h = Mod(ty * 16, 96) == 48;
            var r = new System.Random(tx * 7919 + ty * 104729 + seed);
            if (v && h) return EMETArtImport.LoadTile("Tile_Window_bar_cross");
            if (v) return EMETArtImport.LoadTile($"Tile_Window_bar_v_0{(r.NextDouble() < 0.3 ? 2 : 1)}");
            if (h) return EMETArtImport.LoadTile($"Tile_Window_bar_h_0{(r.NextDouble() < 0.3 ? 2 : 1)}");
            int g = r.Next(1, 9);
            if (g == 8 && r.NextDouble() < 0.6) g = r.Next(1, 8);
            return EMETArtImport.LoadTile($"Tile_Window_glass_0{g}");
        }

        /// <summary>Same as shelf_layout in tmock2.py: weighted random, no repeats among horizontal/vertical neighbours, about half mirrored, ladder/cabinet doors only on the floor row, worn versions mixed in far away.</summary>
        static void PaintShelves(Tilemap tm, int seed)
        {
            var r = new System.Random(seed);
            int cols = 0; for (int x = 72; x > CanvasLeft - 48; x -= 48) cols++;
            int rows = 0; for (int y = FloorRow - 64; y > CanvasTop - 64; y -= 64) rows++;
            var g = new string[rows, cols];
            float total = 0; foreach (var id in ShelfIds) total += Weight[id];
            for (int row = 0; row < rows; row++)
                for (int c = 0; c < cols; c++)
                {
                    bool farUp = row >= 4, farLeft = c >= cols - 2;
                    double pWorn = !(farUp || farLeft) ? 0 : (farUp != farLeft ? 0.25 : 0.5);
                    string k = "01";
                    for (int attempt = 0; attempt < 200; attempt++)
                    {
                        if (r.NextDouble() < pWorn) k = "w" + WornIds[r.Next(WornIds.Length)];
                        else
                        {
                            double pick = r.NextDouble() * total; k = ShelfIds[^1];
                            foreach (var id in ShelfIds) { pick -= Weight[id]; if (pick <= 0) { k = id; break; } }
                            if (FloorOnly.Contains(k) && row != 0) continue;
                        }
                        if (c > 0 && g[row, c - 1] == k) continue;
                        if (row > 0 && g[row - 1, c] == k) continue;
                        bool near = false;
                        if (FloorOnly.Contains(k)) for (int cc = System.Math.Max(0, c - 4); cc < c; cc++) near |= g[row, cc] == k;
                        if (near) continue;
                        break;
                    }
                    g[row, c] = k;

                    int x = 72 - 48 * c, yTop = FloorRow - 64 - 64 * row;
                    if (yTop >= -8 && x >= 0) continue;           // S01's own bookcase
                    var tile = EMETArtImport.LoadTile(k[0] == 'w' ? $"Tile_Bookshelf_Worn_{k.Substring(1)}" : $"Tile_Bookshelf_{k}");
                    if (tile == null) continue;
                    var cell = new Vector3Int(-c, row, 0);
                    tm.SetTile(cell, tile);
                    if (!FloorOnly.Contains(k) && r.NextDouble() < 0.5)
                    {
                        // Mirroring: flip around the cell's center line (48px = 3 units)
                        tm.SetTransformMatrix(cell, Matrix4x4.TRS(new Vector3(3, 0, 0), Quaternion.identity, new Vector3(-1, 1, 1)));
                    }
                }
        }

        static void PaintFloor(Tilemap tm)
        {
            var floors = new[] { EMETArtImport.LoadTile("Tile_Floor_01"), EMETArtImport.LoadTile("Tile_Floor_02"), EMETArtImport.LoadTile("Tile_Floor_03") };
            if (floors[0] == null) return;
            for (int tx = CanvasLeft / PPU; tx < CanvasRight / PPU; tx++)
            {
                if (tx >= 0 && tx < 320 / PPU) continue;
                tm.SetTile(new Vector3Int(tx, -1, 0), floors[Mod(tx, 3)] ?? floors[0]);
            }
        }

        static void PaintHull(Tilemap tm, int seed)
        {
            var joist = EMETArtImport.LoadTile("Tile_Hull_joist");
            if (joist == null) return;
            var p1 = EMETArtImport.LoadTile("Tile_Hull_plate_01");
            var p2 = EMETArtImport.LoadTile("Tile_Hull_plate_02");
            var deep = EMETArtImport.LoadTile("Tile_Hull_deep");
            var rib = EMETArtImport.LoadTile("Tile_Hull_rib");
            var r = new System.Random(seed);
            int rows = Mathf.CeilToInt((CanvasBottom - 164) / (float)PPU);
            for (int j = 0; j < rows; j++)
                for (int tx = CanvasLeft / PPU; tx < CanvasRight / PPU; tx++)
                {
                    int i = tx - CanvasLeft / PPU;
                    Tile t;
                    if (j == 0) t = joist;
                    else if (j <= 4) t = Mod(i + j, 2) == 0 ? p1 : p2;            // staggered 32px steel plates
                    else if (j == 5) t = r.NextDouble() < 0.5 ? (Mod(i + j, 2) == 0 ? p1 : p2) : deep;
                    else t = Mod(i, 6) == 3 ? rib : deep;
                    tm.SetTile(new Vector3Int(tx, -2 - j, 0), t);
                }
        }

        static void Strips(Transform root)
        {
            // Window jamb upward (S01 x=118, width 15)
            Strip(root, "Ext_JambStrip", World(118, 0), new Vector2(15, -CanvasTop), -12);
            // Sill + skirting to the right (S01 rows 143–147)
            Strip(root, "Ext_Sill", World(320, 148), new Vector2(CanvasRight - 320, 5), -4);
            // Floor line to the left (S01 rows 146–147)
            Strip(root, "Ext_FloorLine", World(CanvasLeft, 148), new Vector2(-CanvasLeft, 2), -4);
        }

        static void Strip(Transform root, string name, Vector2 bottomLeft, Vector2 sizePx, int order)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(EMETArtImport.ExtDir + name + ".png");
            if (sprite == null) return;
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.transform.position = bottomLeft;
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = sizePx / PPU;
            sr.sortingLayerName = "RoomWall";
            sr.sortingOrder = order;
        }

        static int Mod(int a, int m) => ((a % m) + m) % m;
    }
}
