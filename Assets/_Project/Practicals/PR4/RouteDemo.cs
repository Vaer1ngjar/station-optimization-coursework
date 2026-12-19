using System.Collections.Generic;
using UnityEngine;

namespace Practicals.PR4
{
    public sealed class RouteDemo : MonoBehaviour
    {
        const int Size = 96, Tile = 8;
        GridSearch grid;
        readonly RoutePlanner planner = new RoutePlanner();
        IReadOnlyList<int> path;
        int cell, goal, step;
        bool astar = true;
        float elapsed;
        Texture2D board;

        void Start() => ResetDemo();
        public void ResetDemo()
        {
            grid = GridSearch.FromRows(Resources.Load<TextAsset>("StationNavigation96").text, out cell, out goal);
            Replan();
        }
        void Replan()
        {
            path = planner.Plan(grid, cell, goal, astar, false);
            step = 0;
            elapsed = 0;
            Paint();
        }
        void Update()
        {
            if (path == null || step + 1 >= path.Count) return;
            elapsed += Time.deltaTime;
            if (elapsed < 0.13f) return;
            elapsed -= 0.13f;
            Advance();
        }
        public bool SetGoal(int target)
        {
            if (target == goal || !grid.Walkable(target)) return false;
            goal = target;
            Replan();
            return true;
        }

        public void Advance()
        {
            if (step + 1 < path.Count) cell = path[++step];
        }
        public Texture2D Board => board;
        public int Steps => path.Count - 1;
        public int Cell => cell;
        public int Goal => goal;
        void Paint()
        {
            if (board == null)
            {
                board = new Texture2D(Size * Tile, Size * Tile, TextureFormat.RGBA32, false);
                board.filterMode = FilterMode.Point;
            }
            var pixels = new Color32[board.width * board.height];
            var route = new HashSet<int>(path);
            for (int y=0;y<board.height;y++)
            for (int x=0;x<board.width;x++)
            {
                int id = x/Tile + y/Tile*Size;
                int dx=x%Tile-Tile/2, dy=y%Tile-Tile/2;
                var color = grid.Walkable(id) ? new Color32(35,51,67,255) : new Color32(107,121,133,255);
                if (x%Tile==0 || y%Tile==0) color=new Color32(20,32,44,255);
                if (route.Contains(id) && dx*dx+dy*dy<12) color=new Color32(67,212,190,255);
                if (id==goal && Mathf.Abs(dx)+Mathf.Abs(dy)<8) color=new Color32(255,183,68,255);
                
                pixels[x+y*board.width]=color;
            }
            board.SetPixels32(pixels);
            board.Apply(false);
        }
        void OnDestroy() { if (board != null) DestroyImmediate(board); }
        void OnGUI()
        {
            if (!board) return;
            float side = Mathf.Min(Screen.width-24,Screen.height-100);
            if (side <= 0) return;
            var rect = new Rect((Screen.width-side)/2,80,side,side);
            GUI.Label(new Rect(rect.x,4,side,24), "ПР 4   /   Маршрут по сетке     •     Клик по клетке задаёт цель");
            if (GUI.Button(new Rect(rect.x,32,140,30),astar?"Алгоритм: A*":"Алгоритм: Дейкстра"))
            { astar=!astar; Replan(); }
            if (GUI.Button(new Rect(rect.x+150,32,90,30),"Сначала")) ResetDemo();
            GUI.Label(new Rect(rect.x+250,35,300,30), Steps<0?"Цель недоступна":$"Шаг {step} из {Steps}    •    Раскрыто {grid.Expanded}");
            GUI.DrawTexture(rect,board);
            float tile = side / Size;
            var actor = new Rect(rect.x+(cell%Size+0.15f)*tile,rect.y+(Size-1-cell/Size+0.15f)*tile,0.7f*tile,0.7f*tile);
            GUI.color = new Color32(114,221,255,255);
            GUI.DrawTexture(actor,Texture2D.whiteTexture);
            GUI.color = Color.white;
            var e=Event.current;
            if (e.type==EventType.MouseDown && rect.Contains(e.mousePosition))
            {
                int x=(int)((e.mousePosition.x-rect.x)*Size/side);
                int y=Size-1-(int)((e.mousePosition.y-rect.y)*Size/side);
                SetGoal(x + y * Size);
                e.Use();
            }
        }
    }
}


