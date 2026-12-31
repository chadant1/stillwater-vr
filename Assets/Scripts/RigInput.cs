using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Stillwater
{
    /// Everything the game knows about the player's body, in tracking space. Index 0 left, 1 right.
    public class RigState
    {
        public Vector3 headPos = new Vector3(0, 1.65f, 0); public Quaternion headRot = Quaternion.identity;
        public Vector3[] pos = { new Vector3(-.2f, 1.2f, .3f), new Vector3(.2f, 1.2f, .3f) }; public Quaternion[] rot = { Quaternion.identity, Quaternion.identity };
        public float[] grip = new float[2], trig = new float[2]; public bool[] prim = new bool[2];
        public Vector2 move; public float turn; public bool crouch, mode;      // mode: held to switch between original and easier
    }
    public interface IRigDriver { void Read(RigState s, float dt); void Pulse(int hand, float amp, float dur); }

    /// Touch controllers through OpenXR.
    public class XRDriver : IRigDriver
    {
        bool crouchWas; bool floorSet; readonly List<XRInputSubsystem> subs = new List<XRInputSubsystem>();
        static readonly XRNode[] Node = { XRNode.LeftHand, XRNode.RightHand };
        public static bool Present { get { var l = new List<XRDisplaySubsystem>(); SubsystemManager.GetSubsystems(l); foreach (var d in l) if (d.running) return true; return false; } }
        /// OpenXR can report poses a moment after the scene has started.
        public static bool Tracked { get { var h = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye); if (!h.isValid) return false; if (h.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool t) && t) return true; return h.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyePosition, out var p) && p.sqrMagnitude > 1e-4f; } }
        /// foveation only sticks once the display is running
        public static void Tune() { var l = new List<XRDisplaySubsystem>(); SubsystemManager.GetSubsystems(l); foreach (var d in l) d.foveatedRenderingLevel = .75f; }
        public static void Head(RigState s)
        {
            var h = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (h.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyePosition, out var p)) s.headPos = p;
            if (h.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyeRotation, out var r)) s.headRot = r;
        }
        public void Read(RigState s, float dt)
        {
            if (!floorSet) { SubsystemManager.GetSubsystems(subs); foreach (var x in subs) floorSet |= x.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor); }
            Head(s);
            for (int i = 0; i < 2; i++)
            {
                var d = InputDevices.GetDeviceAtXRNode(Node[i]); if (!d.isValid) { s.grip[i] = s.trig[i] = 0; continue; }
                if (d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out var p)) s.pos[i] = p;
                if (d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out var r)) s.rot[i] = r;
                d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out s.grip[i]); d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out s.trig[i]);
                d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out s.prim[i]);
            }
            InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out s.move);
            var R = InputDevices.GetDeviceAtXRNode(XRNode.RightHand); R.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out var t); s.turn = t.x;
            R.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool c); if (c && !crouchWas) s.crouch = !s.crouch; crouchWas = c;
            if (!InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out s.mode)) s.mode = false;
        }
        public void Pulse(int h, float a, float d) { var x = InputDevices.GetDeviceAtXRNode(Node[h]); if (x.isValid) x.SendHapticImpulse(0, Mathf.Clamp01(a), d); }
    }

    /// Mouse and keyboard stand-in, so the level can be played and tested without a headset.
    /// WASD wade, Shift faster, Ctrl slower, C crouch, Q lantern in/out of hand, R shutter, Space raise hands,
    /// F take/throw stone, G sounding line (hold), E hold the wheel / touch a marker, M (hold) original or easier mode.
    public class DesktopDriver : IRigDriver
    {
        public float yaw, pitch; public bool scripted;           // scripted = driven by the automated playtest
        public Vector2 move; public float speed = 0.6f; public bool raise, reach, plumb, crouch, mode; public Vector3 reachTarget; public float reachAngle;
        Vector3[] cur = { new Vector3(-.25f, -.42f, .32f), new Vector3(.25f, -.42f, .32f) }; float[] grip = new float[2], trig = new float[2];
        readonly Queue<(int hand, Vector3 local, float grip, float trig, float time)> seq = new Queue<(int, Vector3, float, float, float)>(); float seqT, ropeG; bool holdL, holdR;
        public bool Busy => seq.Count > 0;
        public void Seq(int h, Vector3 local, float g, float t, float time) => seq.Enqueue((h, local, g, t, time));
        public void ToggleLantern()
        {
            var o = PlayerRig.LanternRest; if (!holdL) { Seq(0, o, 0, 0, .25f); Seq(0, o, 1, 0, .12f); holdL = true; } else { Seq(0, o, 1, 0, .3f); Seq(0, o, 0, 0, .12f); holdL = false; }
        }
        public void Shutter() { if (holdL) { Seq(0, new Vector3(-.25f, -.3f, .4f), 1, 1, .1f); Seq(0, new Vector3(-.25f, -.3f, .4f), 1, 0, .08f); } else { var o = PlayerRig.LanternRest; Seq(1, o + new Vector3(0, -.05f, .1f), 0, 0, .2f); Seq(1, o + new Vector3(0, -.05f, .1f), 0, 1, .1f); Seq(1, o + new Vector3(0, -.05f, .1f), 0, 0, .1f); } }
        public void Throw() { var o = PlayerRig.StoneRest; Seq(1, o, 0, 0, .3f); Seq(1, o, 1, 0, .1f); Seq(1, new Vector3(.25f, -.1f, .05f), 1, 0, .35f); Seq(1, new Vector3(.12f, .12f, .75f), 1, 0, .10f); Seq(1, new Vector3(.12f, .1f, .8f), 0, 0, .15f); }
        public void Read(RigState s, float dt)
        {
            var k = Keyboard.current; var ms = Mouse.current;
            if (!scripted && k != null && ms != null)
            {
                if (ms.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked; if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
                if (Cursor.lockState == CursorLockMode.Locked) { var d = ms.delta.ReadValue() * 0.09f; yaw += d.x; pitch = Mathf.Clamp(pitch - d.y, -80, 80); }
                move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                speed = k.leftShiftKey.isPressed ? 1f : k.leftCtrlKey.isPressed ? 0.3f : 0.6f; if (k.cKey.wasPressedThisFrame) crouch = !crouch; raise = k.spaceKey.isPressed;
                if (!Busy) { if (k.qKey.wasPressedThisFrame) ToggleLantern(); if (k.rKey.wasPressedThisFrame) Shutter(); if (k.fKey.wasPressedThisFrame) Throw(); }
                mode = k.mKey.isPressed; plumb = k.gKey.isPressed; reach = k.eKey.isPressed; if (reach) { reachAngle += dt * 95; Aim(); }
            }
            s.headRot = Quaternion.Euler(pitch, yaw, 0); s.headPos = new Vector3(0, 1.65f, 0); s.move = Vector2.ClampMagnitude(move, 1) * speed; s.turn = 0; s.crouch = crouch; s.mode = mode;
            Quaternion body = Quaternion.Euler(0, yaw, 0);
            for (int i = 0; i < 2; i++)
            {
                Vector3 rest = new Vector3(i == 0 ? -.25f : .25f, raise ? (crouch ? .20f : .05f) : i == 0 && holdL ? -.12f : -.36f, raise ? .38f : .42f); float g = i == 0 && holdL ? 1 : 0, t = 0, rate = 6;
                if (i == 1 && (plumb || holdR)) { if (!holdR) { Seq(1, PlayerRig.ReelRest, 0, 0, .25f); Seq(1, PlayerRig.ReelRest, 1, 0, .1f); holdR = true; } if (!plumb && !Busy) { Seq(1, PlayerRig.ReelRest, 1, 0, .25f); Seq(1, PlayerRig.ReelRest, 0, 0, .1f); holdR = false; } g = 1; t = Busy ? 0 : 0.30f; rest = new Vector3(.2f, -.25f, .65f); }
                if (seq.Count > 0 && seq.Peek().hand == i) { var q = seq.Peek(); rest = q.local; g = q.grip; t = q.trig; rate = 1.6f / Mathf.Max(q.time, .05f); if (q.time > 0.3f) rate = 7; }
                Vector3 want = rest; bool world = reach && seq.Count == 0 && !(i == 1 && holdR);
                if (world)
                {
                    var w = PlayerRig.I.valveNear; var rope = w ? null : BellRope.InReach; Vector3 wp = rope ? rope.Pull(reachAngle, out ropeG) : w ? w.RimPoint(reachAngle + (i == 0 ? 180 : 0)) : reachTarget;
                    want = Quaternion.Inverse(body) * (PlayerRig.I.transform.InverseTransformPoint(wp) - PlayerRig.I.Offset - s.headPos); g = rope ? ropeG : w ? 1 : 0; rate = 30; if (w == null && i == 0) { want = rest; g = holdL ? 1 : 0; rate = 6; }
                }
                cur[i] = Vector3.Lerp(cur[i], want, 1 - Mathf.Exp(-rate * dt)); grip[i] = g; trig[i] = t;
                s.pos[i] = s.headPos + body * cur[i]; s.rot[i] = body * Quaternion.Euler(-70, 0, 0); s.grip[i] = g; s.trig[i] = t;
            }
            if (seq.Count > 0) { seqT += dt; if (seqT >= seq.Peek().time) { seqT = 0; seq.Dequeue(); } }
        }
        void Aim() { var h = PlayerRig.I; float b = 2.2f; reachTarget = h.HeadPos + h.HeadFwd * .6f; foreach (var m in Marker.All) { float d = Vector3.Distance(m.transform.position, h.HeadPos); if (d < b) { b = d; reachTarget = m.transform.position; } } }
        public void Pulse(int hand, float amp, float dur) { PlayerRig.PulseLog += amp * dur; }
    }
}
