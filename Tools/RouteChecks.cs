using System;
using System.Linq;
using LivingRoomMR;

// Compile alongside Runtime/Demo/GridRoute.cs in a console project.
static class RouteChecks
{
    static void Main()
    {
        const int width = 44, height = 36;
        int Cell(float x, float z) => (int)Math.Floor(z / 0.1f + height / 2) * width +
                                      (int)Math.Floor(x / 0.1f + width / 2);
        bool Covers(int i, float x, float z, float hx, float hz) =>
            Math.Abs((i % width + 0.5f - width / 2) * 0.1f - x) < hx + 0.09f &&
            Math.Abs((i / width + 0.5f - height / 2) * 0.1f - z) < hz + 0.09f;
        var occupied = new bool[width * height];
        for (int i = 0; i < occupied.Length; i++)
            occupied[i] = i % width == 0 || i % width == width - 1 || i < width ||
                          i >= width * (height - 1) || Covers(i, -0.95f, 0.3f, 0.725f, 0.42f) ||
                          Covers(i, 0.45f, -0.65f, 0.725f, 0.36f);
        int start = Cell(-1.85f, -0.65f), goal = Cell(1.85f, -0.65f);
        var baseline = GridRoute.Find(occupied,width,start,goal);
        var table = GridRoute.Find(occupied,width,start,goal,i => false);
        var longer = GridRoute.Find(occupied,width,start,goal,i => Covers(i,0.45f,-1.30f,0.12f,0.19f));
        var sealedEntry = GridRoute.Find(occupied,width,start,goal,i => Covers(i,-1.85f,-0.65f,0.12f,0.19f));
        if (baseline.Length == 0 || !table.SequenceEqual(baseline) || longer.Length <= baseline.Length ||
            sealedEntry.Length != 0) throw new Exception("Route scenario regression");
        Console.WriteLine($"PASS unchanged {table.Length}, detour {longer.Length}, blocked {sealedEntry.Length}");
    }
}
