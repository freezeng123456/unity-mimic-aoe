using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class OutcropGeometryTests
    {
        [TestCase(.75f,0)] [TestCase(1.5f,1)] [TestCase(1.5f,7)] [TestCase(2.5f,2)]
        public void MeshHasFiniteSurfaceGeometryInsideNavigationFootprint(float halfExtent,int variation)
        {
            var mesh=OutcropArt.CreateMesh(halfExtent,variation);
            try
            {
                var vertices=mesh.vertices;var normals=mesh.normals;var triangles=mesh.triangles;
                Assert.IsNotEmpty(vertices);Assert.IsNotEmpty(triangles);
                Assert.AreEqual(vertices.Length,normals.Length);
                Assert.AreEqual(vertices.Length,mesh.uv.Length);
                Assert.AreEqual(vertices.Length,mesh.tangents.Length);
                Assert.That(triangles.Length%3,Is.Zero);
                foreach(var v in vertices)
                {
                    foreach(var n in new[]{v.x,v.y,v.z})Assert.IsTrue(!float.IsNaN(n)&&!float.IsInfinity(n));
                    Assert.LessOrEqual(Mathf.Abs(v.x),halfExtent+.00001f);
                    Assert.LessOrEqual(Mathf.Abs(v.z),halfExtent+.00001f);Assert.GreaterOrEqual(v.y,0);
                }
                for(int i=0;i<triangles.Length;i+=3)
                {
                    for(int j=0;j<3;j++)Assert.That(triangles[i+j],Is.InRange(0,vertices.Length-1));
                    var a=vertices[triangles[i]];var b=vertices[triangles[i+1]];var c=vertices[triangles[i+2]];
                    Assert.Greater(Vector3.Cross(b-a,c-a).sqrMagnitude,1e-17f,"No collapsed surface triangle");
                }
                Assert.That(mesh.bounds.min.y,Is.EqualTo(0).Within(.00001f));
                Assert.Greater(mesh.bounds.size.y,.1f);
            }
            finally{UnityEngine.Object.DestroyImmediate(mesh);}
        }
        [Test]
        public void EnvironmentTexturesLoadAsTexture2DAndRockMaterialUsesTheAuthoredMaps()
        {
            const string root="Environment140/";
            foreach(string name in new[]{"GrassAlbedo","GrassNormal","SoilAlbedo","SoilNormal","RockAlbedo","RockNormal"})
            {
                var texture=Resources.Load<Texture2D>(root+name);
                Assert.IsNotNull(texture,name+" must load as a Texture2D; a cubemap import cannot supply the terrain or rock sampler");
                Assert.AreEqual(1024,texture.width,name+" width");
                Assert.AreEqual(1024,texture.height,name+" height");
            }
            var material=Resources.Load<Material>(root+"RockMoss");
            Assert.IsNotNull(material);
            Assert.AreSame(Resources.Load<Texture2D>(root+"RockAlbedo"),material.GetTexture("_BaseMap"),
                "Rock albedo must be bound to the shipped Texture2D resource");
            Assert.AreSame(Resources.Load<Texture2D>(root+"RockNormal"),material.GetTexture("_BumpMap"),
                "Rock normals must be bound to the shipped Texture2D resource");
        }
        [Test]
        public void AuthoredCatalogRetainsSurfaceDataAndSourceOwnership()
        {
            var sources=Resources.LoadAll<Mesh>("Environment140/RockMossLODs").OrderBy(m=>m.name,StringComparer.Ordinal).ToArray();
            Assert.AreEqual(2,sources.Length,"The two selected CC0 rocks must ship with the build");
            Assert.IsNotNull(Resources.Load<Material>("Environment140/RockMoss"));
            for(int i=0;i<sources.Length;i++)
            {
                var source=sources[i];Assert.IsTrue(source.isReadable);
                Assert.That(source.triangles.Length/3,Is.InRange(1000,3000));
                var original=source.vertices;
                var first=OutcropArt.CreateMesh(1.5f,i+sources.Length);
                var second=OutcropArt.CreateMesh(1.5f,i+sources.Length);
                try
                {
                    Assert.AreNotSame(source,first);Assert.AreNotSame(first,second);
                    CollectionAssert.AreEqual(source.triangles,first.triangles);
                    CollectionAssert.AreEqual(source.uv,first.uv);
                    CollectionAssert.AreEqual(first.vertices,second.vertices);
                    var rotation=Quaternion.Euler(0,90,0);
                    var sourceNormals=source.normals;var sourceTangents=source.tangents;
                    var normals=first.normals;var tangents=first.tangents;
                    Assert.AreEqual(original.Length,sourceNormals.Length);
                    Assert.AreEqual(original.Length,sourceTangents.Length);
                    for(int j=0;j<normals.Length;j++)
                    {
                        Assert.Less((rotation*sourceNormals[j]-normals[j]).sqrMagnitude,1e-10f);
                        var expected=rotation*new Vector3(sourceTangents[j].x,sourceTangents[j].y,sourceTangents[j].z);
                        Assert.Less((expected-new Vector3(tangents[j].x,tangents[j].y,tangents[j].z)).sqrMagnitude,1e-10f);
                        Assert.AreEqual(sourceTangents[j].w,tangents[j].w);
                    }
                    CollectionAssert.AreEqual(original,source.vertices,"Source geometry remains shared and unchanged");
                }
                finally{UnityEngine.Object.DestroyImmediate(first);UnityEngine.Object.DestroyImmediate(second);}
                Assert.IsTrue(source!=null,"Releasing an owned clone must not release its imported source");
            }
        }
        [Test] public void UnitySphereBaselineHasHalfUnitMeshRadius()
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            try
            {
                var bounds=go.GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.That(bounds.extents.x,Is.EqualTo(.5f).Within(.001f));Assert.That(bounds.extents.z,Is.EqualTo(.5f).Within(.001f));
                TestContext.WriteLine("Unity Sphere mesh bounds: "+bounds);
            }
            finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test] public void BlockedFootprintUsesOuterEdgesOfThreeByThreeOccupiedCells()
        {
            var grid=new GridNavigation();var point=new Vector2(64,35);
            var rect=GridNavigation.BlockedFootprint(point,1.8f);grid.SetBlocked(point,1.8f,true);
            Assert.AreEqual(new Rect(62.5f,33.5f,3,3),rect);
            foreach(var p in new[]{new Vector2(rect.xMin,35),new Vector2(rect.xMax,35),new Vector2(64,rect.yMin),new Vector2(64,rect.yMax)})
                Assert.IsFalse(grid.IsWalkable(p,.01f),"Occupied edge "+p);
            foreach(var p in new[]{new Vector2(rect.xMin-.03f,35),new Vector2(rect.xMax+.03f,35),new Vector2(64,rect.yMin-.03f),new Vector2(64,rect.yMax+.03f)})
                Assert.IsTrue(grid.IsWalkable(p,.01f),"Outside physical edge plus unit radius "+p);
        }
        [TestCase(.4f)] [TestCase(1.8f)] [TestCase(2.2f)]
        public void ExposedFootprintPreservesExistingCellBlocking(float radius)
        {
            var grid=new GridNavigation(32,32);var point=new Vector2(12.2f,13.7f);grid.SetBlocked(point,radius,true);
            int r=Mathf.FloorToInt(radius),cx=Mathf.RoundToInt(point.x),cy=Mathf.RoundToInt(point.y);
            for(int y=8;y<=20;y++)for(int x=6;x<=18;x++)
                Assert.AreEqual(!(Mathf.Abs(x-cx)<=r&&Mathf.Abs(y-cy)<=r),grid.IsWalkable(new Vector2(x,y),.001f),x+","+y);
            grid.SetBlocked(point,radius,false);
            for(int y=8;y<=20;y++)for(int x=6;x<=18;x++)Assert.IsTrue(grid.IsWalkable(new Vector2(x,y),.001f));
        }
    }
}
