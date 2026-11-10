using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Frontier;

public sealed class FrenchCharacterReview141 : MonoBehaviour
{
    public SkinnedUnitAsset asset; public Font font;
    int frame; string caption;
    [Serializable] sealed class Sample
    {
        public int frame; public string state; public float soleMinY, jacketDeformation;
        public Vector3 leftHand, rightHand, leftFoot, rightFoot;
    }
    [Serializable] sealed class Receipt
    {
        public string scope = "French 1870-71 isolated character candidate; locomotion only, not installed in gameplay";
        public string sources = "Andy Woodhead geometry/textures CC BY 4.0; Rocketbox locomotion MIT; British rig CC BY 4.0";
        public int triangles, skins, frames; public float maxJacketDeformation; public bool allFinite = true;
        public List<Sample> samples = new List<Sample>();
    }
    IEnumerator Start()
    {
        var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-reviewOutput");
        if (index < 0) throw new Exception("-reviewOutput is required"); string output = args[index + 1];
        Directory.CreateDirectory(Path.Combine(output, "frames"));
        Application.runInBackground = true; QualitySettings.vSyncCount = 0; Application.targetFrameRate = 30; Time.captureDeltaTime = 1f / 30;
        var actors = new SkinnedUnitAnimation[2]; var roots = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            roots[i] = new GameObject("French view " + i).transform;
            roots[i].position = new Vector3(i == 0 ? -1.05f : 1.05f, 0, 0);
            roots[i].rotation = Quaternion.Euler(0, i == 0 ? 0 : 60, 0);
            actors[i] = asset.Create(roots[i]); actors[i].ResetPlayback(0, 1);
            foreach (var s in actors[i].GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
        }
        var skins = actors[0].GetComponentsInChildren<SkinnedMeshRenderer>();
        var jacket = skins.First(s => s.name.StartsWith("Jacket")); var shoes = skins.First(s => s.name.StartsWith("Shoes"));
        var animator = actors[0].GetComponentInChildren<Animator>();
        var receipt = new Receipt { triangles = skins.Sum(s => s.sharedMesh.triangles.Length / 3), skins = skins.Length };
        var baked = new Mesh(); Vector3[] baseline = null; var capture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        for (frame = 0; frame < 360; frame++)
        {
            float time = frame / 30f; bool moving = time >= 2 && time < 8 || time >= 10;
            var pose = new AnimationPose { state = moving ? UnitPoseState.Move : UnitPoseState.Idle, moving = moving };
            caption = time < 2 ? "Idle / original textures" : time < 8 ? "Walk / transferred skin" : time < 10 ? "Stop / blend to idle" : "RTS distance / walking";
            if (frame == 300)
            {
                Camera.main.orthographicSize = 5; Camera.main.transform.position = new Vector3(5, 9, 10);
                Camera.main.transform.LookAt(new Vector3(0, .8f, 0));
            }
            foreach (var actor in actors)
            {
                actor.Apply(pose, time);
                if (actor.UsingFallbackIdle || actor.CurrentState != pose.state) throw new Exception("French motion did not play");
            }
            if (frame == 0) { jacket.BakeMesh(baked); baseline = baked.vertices; }
            if (frame % 10 == 0)
            {
                jacket.BakeMesh(baked); var points = baked.vertices; float deformation = 0;
                for (int v = 0; v < points.Length; v++) deformation = Mathf.Max(deformation, Vector3.Distance(points[v], baseline[v]));
                receipt.maxJacketDeformation = Mathf.Max(receipt.maxJacketDeformation, deformation);
                foreach (var skin in skins)
                {
                    skin.BakeMesh(baked);
                    foreach (var p in baked.vertices)
                        if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) || float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z))
                            throw new Exception("Nonfinite deformed French vertex");
                }
                shoes.BakeMesh(baked); float sole = baked.vertices.Min(p => shoes.transform.TransformPoint(p).y);
                receipt.samples.Add(new Sample { frame = frame, state = pose.state.ToString(), soleMinY = sole, jacketDeformation = deformation,
                    leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand).position, rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand).position,
                    leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot).position, rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot).position });
            }
            yield return new WaitForEndOfFrame(); capture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); capture.Apply(false);
            byte[] png = capture.EncodeToPNG(); File.WriteAllBytes(Path.Combine(output, "frames", frame.ToString("D4") + ".png"), png);
            if (frame == 30 || frame == 100 || frame == 160 || frame == 330) File.WriteAllBytes(Path.Combine(output, "preview-" + frame + ".png"), png);
        }
        receipt.frames = frame; File.WriteAllText(Path.Combine(output, "receipt.json"), JsonUtility.ToJson(receipt, true));
        if (receipt.maxJacketDeformation < .08f) throw new Exception("French skin remained rigid");
        Debug.Log("FRENCH141_MOTION_REVIEW_PASS " + JsonUtility.ToJson(receipt)); Destroy(baked); Destroy(capture); Application.Quit(0);
    }
    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { font = font, fontSize = 18 }; style.normal.textColor = new Color(.88f, .87f, .82f);
        GUI.Label(new Rect(28, 20, 1200, 28), "FRENCH INFANTRY 1870-71 / FREE CHARACTER CANDIDATE", style);
        style.fontSize = 15;
        GUI.Label(new Rect(28, 52, 1200, 28), "Original uniform and textures / 20,990 triangles / 67-bone skin / locomotion study", style);
        GUI.Label(new Rect(28, 645, 1200, 28), "Front and three-quarter views. Weapon handling and combat are separate work.", style);
        GUI.Label(new Rect(28, 680, 1200, 28), caption, style);
    }
}
