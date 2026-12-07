using System;
using LivingRoomMR;
using UnityEngine;

namespace UnityEngine
{
    public class MonoBehaviour { public readonly Transform transform = new Transform(); }
    public class SerializeField : Attribute {}
    public class Transform
    {
        public Vector3 InverseTransformPoint(Vector3 point) => point;
        public Vector3 TransformPoint(Vector3 point) => point;
        public Vector3 TransformPoint(float x,float y,float z) => new Vector3(x,y,z);
    }
    public struct Vector2
    {
        public readonly float x,y;
        public Vector2(float x,float y) { this.x=x; this.y=y; }
        public float sqrMagnitude => x*x+y*y;
        public static Vector2 operator -(Vector2 a,Vector2 b) => new Vector2(a.x-b.x,a.y-b.y);
        public static float Dot(Vector2 a,Vector2 b) => a.x*b.x+a.y*b.y;
    }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z) { this.x=x; this.y=y; this.z=z; }
        public static Vector3 operator +(Vector3 a,Vector3 b) => new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b) => new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
    }
    public struct Quaternion
    {
        public readonly int quarter;
        public Quaternion(int quarter) { this.quarter=quarter; }
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.quarter);
        public static Vector3 operator *(Quaternion q,Vector3 a)
        {
            double turn = q.quarter * Math.PI / 2;
            return new Vector3((float)(Math.Cos(turn)*a.x+Math.Sin(turn)*a.z),a.y,
                (float)(-Math.Sin(turn)*a.x+Math.Cos(turn)*a.z));
        }
    }
    public struct Pose
    {
        public readonly Vector3 position;
        public readonly Quaternion rotation;
        public Pose(Vector3 p, Quaternion q) { position=p; rotation=q; }
    }
    public static class Mathf
    {
        public static float Abs(float x) => Math.Abs(x);
        public static float Round(float x) => (float)Math.Round(x);
        public static float Min(float x,float y) => Math.Min(x,y);
        public static float Max(float x,float y) => Math.Max(x,y);
    }
    public class Mesh
    {
        public string name;
        public Vector3[] vertices;
        public int[] triangles;
        public void RecalculateBounds() {}
        public void RecalculateNormals() {}
    }
}

static class VerifyGeometry
{
    static void Expect(bool result, string name)
    {
        if (!result)
            throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }
    static Pose At(float x, float z, int rotation = 0) =>
        new Pose(new Vector3(x,0,z), new Quaternion(rotation));
    static void CheckMesh(Vector2[] outline, float expectedArea, string name)
    {
        Mesh mesh = RoomPolygonMesh.Create(outline,name);
        Expect(mesh != null, name + " triangulates");
        float area=0f;
        for (int i=0;i<mesh.triangles.Length;i+=3)
        {
            var a=mesh.vertices[mesh.triangles[i]];
            var b=mesh.vertices[mesh.triangles[i+1]]-a;
            var c=mesh.vertices[mesh.triangles[i+2]]-a;
            float signedArea=(b.z*c.x-b.x*c.z)*0.5f;
            if (signedArea<=0f)
                throw new Exception(name + " face winding");
            area+=signedArea;
        }
        Expect(Math.Abs(area-expectedArea)<0.0001f, name + " preserves area and faces upward");
    }
    static int Main()
    {
        var room = new BuildSurface();
        var rectangle = BuildSurface.Rectangle(4,2);
        room.Configure(BuildSurface.Kind.Table,rectangle);
        Expect(room.ContainsFootprint(At(0,0.65f),new Vector2(0.55f,0.2f)), "table placement");
        Expect(!room.ContainsFootprint(At(0,0.65f,1),new Vector2(0.55f,0.2f)), "rotated edge overhang");
        Expect(!room.ContainsFootprint(At(0,0.8f),new Vector2(0.1f,0.21f)), "edge overhang");
        var snapped=room.Snap(new Vector3(0.118f,0.002f,0.06f),0.05f);
        Expect(Math.Abs(snapped.x-0.1f)<0.0001f && Math.Abs(snapped.z-0.05f)<0.0001f &&
               snapped.y==0f,"plane snap");
        var concave = new[] { new Vector2(-3,-2),new Vector2(3,-2),new Vector2(3,2),
            new Vector2(0.5f,2),new Vector2(0.5f,0),new Vector2(-0.5f,0),
            new Vector2(-0.5f,2),new Vector2(-3,2) };
        room.Configure(BuildSurface.Kind.Floor,concave);
        Expect(!room.ContainsFootprint(At(0,0.4f),new Vector2(1,0.2f)), "concave notch rejects four interior corners");
        Expect(room.ContainsFootprint(At(0,-0.5f),new Vector2(1,0.2f)), "valid concave floor placement");
        CheckMesh(rectangle,8f,"rectangle");
        CheckMesh(concave,22f,"concave room");
        Array.Reverse(concave);
        CheckMesh(concave,22f,"reversed outline");
        var redundant = new[] { new Vector2(-2,-1),new Vector2(0,-1),new Vector2(2,-1),
            new Vector2(2,1),new Vector2(-2,1),new Vector2(-2,-1) };
        CheckMesh(redundant,8f,"collinear and repeated points");
        return 0;
    }
}
