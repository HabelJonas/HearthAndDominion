using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Villagers, soldiers, monks, riders on their horses, and the minotaur.</summary>
    public sealed class Person : Limbs
    {
        int hips, chest, headBone, cape, cape2, shield, seat, steed; int[] skirt; readonly int[] arm = new int[2], fore = new int[2], hand = new int[2], thigh = new int[2], shin = new int[2], foot = new int[2]; float armLong, legLong; Quad horse; Vector3 mount; bool rides;
        float phase, go, run, fade = 1, round, before, wind; int state = -1, rounds, tick; Pose from, now; Act act;
        GameObject right, left, load, back; string rightName, leftName, loadName, backName; Transform rope, line, stringA, stringB, fish, arrow; Clip clip;

        protected override void Prepare()
        {
            var f = Figure; hips = f.Find("Hips"); chest = f.Find("Chest"); headBone = f.Find("Head"); cape = f.Find("Cape"); cape2 = f.Find("Cape2"); shield = f.Find("Shield"); for (int i = 0; i < 2; i++) { string s = i == 0 ? "R" : "L"; arm[i] = f.Find("Arm" + s); fore[i] = f.Find("Fore" + s); hand[i] = f.Find("Hand" + s); thigh[i] = f.Find("Thigh" + s); shin[i] = f.Find("Shin" + s); foot[i] = f.Find("Foot" + s); }
            if (f.Find("SkirtFR") >= 0) skirt = new[] { f.Find("SkirtFR"), f.Find("SkirtFL"), f.Find("SkirtBR"), f.Find("SkirtBL"), f.Find("HemFR"), f.Find("HemFL"), f.Find("HemBR"), f.Find("HemBL") };
            armLong = (f.Rest(arm[0]).y - f.Rest(hand[0]).y) / .66f; rides = f.Find("Body") >= 0; seat = f.Find("Seat"); steed = f.Find("Body"); if (rides) { horse = new Quad(f, own); mount = f.Rest(hips) - new Vector3(0, .84f, 0); } legLong = rides ? 1 : f.Rest(hips).y / .84f; from = now = Pose.Stand;
        }

        // ---------- things in the hands ----------
        void Give(ref GameObject slot, ref string name, string wanted, float scale = 1) { if (name == wanted) return; name = wanted; if (slot) Destroy(slot); slot = null; if (wanted == null) return; slot = assets.Spawn(wanted, transform, side); slot.transform.localScale = Vector3.one * scale; }
        Transform Get(ref Transform t, string model) { if (!t) t = assets.Spawn(model, transform, side).transform; if (!t.gameObject.activeSelf) t.gameObject.SetActive(true); return t; }
        static void Away(Transform t) { if (t && t.gameObject.activeSelf) t.gameObject.SetActive(false); }
        static bool InLeft(string item) => item is "Bow" or "ToolBasket";
        static float SizeOf(string tool) => tool switch { "ToolHammer" => .82f, "ToolRod" => 1, "ToolBasket" => .9f, _ => 1 };

        public override void SetRound(float t) { round = before = t; fade = 1; }

        // ---------- which movement ----------
        Clip ClipFor(in Mood m)
        {
            int n = m.Blows; switch (m.Act)
            {
                case Act.Chop: return Moves.Chop; case Act.Split: return Moves.Split; case Act.Mine: return rounds % 2 == 0 ? Moves.MineA : Moves.MineB; case Act.Berries: return Moves.Berries; case Act.Hoe: return Moves.Hoe; case Act.Scythe: return Moves.Scythe; case Act.Fish: return Moves.Fish; case Act.Butcher: return Moves.Butcher; case Act.Pray: return Moves.Pray; case Act.Bless: return Moves.Bless; case Act.Preach: return Moves.Preach; case Act.Throw: return Moves.Throw; case Act.Dip: return Moves.Dip; case Act.Douse: return Moves.Douse; case Act.Bake: return Moves.Bake; case Act.Knead: return Moves.Knead; case Act.Stir: return Moves.Stir; case Act.Tread: return Moves.Tread; case Act.Weave: return Moves.Weave; case Act.Shear: return Moves.Shear;
                case Act.Hammer: return ((rounds / 2 + (int)(own * 3)) % 3) switch { 0 => Moves.Hammer, 1 => Moves.HammerLow, _ => Moves.HammerHigh }; case Act.Shoot: return m.Weapon == "Crossbow" ? Moves.Crossbow : Moves.Bow;
                case Act.Fight: if (rides) return m.Weapon is "Lance" or "Xyston" ? Moves.LanceHit : Moves.Stab; if (m.Weapon == "Dory") return n % 4 == 3 ? Moves.SpearLow : Moves.SpearHigh; if (m.Weapon == "Spear") return n % 3 == 2 ? Moves.SpearHigh : Moves.SpearLow; return n % 4 == 3 ? Moves.Cleave : n % 4 == 1 ? Moves.SweepL : Moves.SweepR;
            }
            return null;
        }

        /// <summary>A quarter second for the blow, half a second after it, and the rest until the next one.</summary>
        static float Beat(float seconds, float interval) => seconds < .5f ? seconds : Mathf.Min(1.5f, .5f + (seconds - .5f) / Mathf.Max(.3f, interval - .5f));

        public override void Step(in Mood m)
        {
            clock += m.Dt; float v = m.Speed / size; go = Mathf.MoveTowards(go, v > .35f ? 1 : 0, m.Dt * 7); run = Mathf.MoveTowards(run, Mathf.InverseLerp(2.4f, 4.6f, v), m.Dt * 4); float moved = m.Moved / size; phase += moved / (Moves.Stride(run) * legLong); phase -= Mathf.Floor(phase); wind = Mathf.Lerp(wind, v, 1 - Mathf.Exp(-5 * m.Dt));
            bool acts = m.Act != Act.None && (v < 1 || rides); var doing = acts ? m.Act : Act.None; if (doing != act) { act = doing; round = before = 0; rounds = 0; } bool blows = act is Act.Fight or Act.Shoot or Act.Throw; int kind; Pose p;
            if (rides) { float t = m.Blow; float push = t < .12f ? -Smooth(0, .12f, t) * .5f : t < .25f ? Mathf.Lerp(-.5f, 1, Smooth(.12f, .25f, t)) : t < .7f ? 1 - Smooth(.25f, .7f, t) : 0; float rear = m.Blows % 5 == 4 && act == Act.Fight && t < .5f ? Mathf.Sin(t / .5f * Mathf.PI) * .5f : 0; horse.Step(m.Dt, moved, v, m.Calm, v < 1 ? push * .5f : 0, rear); }
            if (acts)
            {
                clip = act == Act.Haul ? null : ClipFor(m); if (blows) { round = Beat(m.Blow, m.Interval); kind = (int)act * 100 + m.Blows % 60; }
                else
                {
                    before = round; round += m.Dt * m.Rate / (clip?.Seconds ?? 1.25f); bool over = round >= 1; if (over) { round -= 1; rounds++; } if (clip != null ? clip.Struck(before, round) : over || before < .5f && round >= .5f) Struck?.Invoke(); if (over && act != Act.Haul) clip = ClipFor(m); kind = (int)act * 100 + (act == Act.Hammer ? rounds / 2 % 3 : 0);
                }
                p = act == Act.Haul ? Moves.Haul(round) : clip.At(round);
            }
            else { p = rides ? Saddle(m) : Pose.Lerp(Moves.Idle(clock, own), Moves.Walk(phase, run), Mathf.SmoothStep(0, 1, go)); Carry(ref p, m); kind = m.Load != null ? 1 + m.Load.Length : m.Angry ? 30 : 0; }
            if (kind != state) { state = kind; from = now; fade = 0; } if (fade < 1) { fade = Mathf.Min(1, fade + m.Dt / (blows ? .1f : .24f)); p = Pose.Lerp(from, p, Mathf.SmoothStep(0, 1, fade)); } now = p;
            if (m.Hurt < .4f) { float k = Mathf.Sin(Mathf.Sqrt(m.Hurt / .4f) * Mathf.PI), to = own > .5f ? 1 : -1; p.Chest += new Vector3(-13, 15 * to, 4 * to) * k; p.Head += new Vector3(-14, 8 * to, 0) * k; p.Hip += new Vector3(0, -.03f, -.08f) * k; }
            if (!m.Shown || !Always && !Figure.Skin.isVisible && tick++ % 6 != 0) return; Hold(m, p); Solve(p); Things(m, p); Figure.Commit();
        }

        /// <summary>How each kind of weapon or load is carried along.</summary>
        void Carry(ref Pose p, in Mood m)
        {
            float s = Mathf.Sin(phase * Mathf.PI * 2) * go, c = Mathf.Cos(phase * Mathf.PI * 2) * go, y = p.Hip.y, r = run * go; if (rides) y = 0;
            if (m.Tool == "ToolBucketFull") { p.HandR = new(.5f, .86f + y, .06f - c * .07f); p.HandL = new(-.66f, 1.12f + y + s * .03f, .08f + c * .1f); p.ElbowL = new(-.3f, -1, -.2f); p.Tool = Quaternion.Euler(c * 7, 0, s * 4); p.Chest = new(p.Chest.x, p.Chest.y * .5f, p.Chest.z + 8); return; }
            if (m.Tool == "ToolBucket") { p.HandR.x = .5f; p.Tool = Quaternion.Euler(c * -26, 0, 4); return; }
            switch (m.Load)
            {
                case "Push": float crank = clock * 5.5f, still = 1 - go; p.HandR = new(.27f, 1.12f + y + Mathf.Sin(crank) * .17f * still, .56f + Mathf.Cos(crank) * .15f * still + s * .03f); p.HandL = new(-.27f, 1.12f + y - Mathf.Sin(crank) * .17f * still, .56f - Mathf.Cos(crank) * .15f * still - s * .03f); p.ElbowR = new(.7f, -.5f, -.4f); p.ElbowL = new(-.7f, -.5f, -.4f); p.Chest.y *= .3f; p.Chest.x += 8 + 13 * go; p.HipTurn.x += 6 * go; return;
                case "LoadWood" or "LoadCloth": p.HandR = new(.4f, 1.72f + y, .3f); p.ElbowR = new(.9f, -.3f, .1f); p.Chest += new Vector3(2, 0, -4); p.Chest.y *= .5f; return;
                case "LoadWater": p.HandR = new(.62f, 1.56f + y, .06f); p.HandL = new(-.62f, 1.56f + y, .06f); p.ElbowR = new(.3f, -1, .2f); p.ElbowL = new(-.3f, -1, .2f); p.Chest.y *= .35f; p.Chest.x += 3; return;
                case "LoadFood" or "LoadStone" or "LoadGold" or "LoadBread" or "LoadAle" or "LoadWine": bool heavy = m.Load is not ("LoadFood" or "LoadBread"); float low = heavy ? .92f : 1; p.HandR = new(.3f, low + y, .4f + c * .01f); p.HandL = new(-.3f, low + y, .4f - c * .01f); p.ElbowR = new(.6f, -.3f, -.7f); p.ElbowL = new(-.6f, -.3f, -.7f); p.Chest.y *= .35f; p.Chest.x -= heavy ? 9 : 5; p.HipTurn.x -= heavy ? 3 : 0; return;
            }
            switch (m.Weapon)
            {
                case "Spear" or "Dory" or "Crozier" or "Thyrsos" when !rides:
                    float grip = m.Weapon == "Dory" ? 1.2f : 1.04f; bool staff = m.Weapon is "Crozier" or "Thyrsos"; if (m.Angry && !staff) { p.HandR = new(.42f, 1.06f + y, -.12f + s * .05f); p.Tool = Pose.Aim(new(-.12f, .14f, .98f), Vector3.down); p.HandL = new(-.16f, 1.16f + y, .34f); p.Shield = Quaternion.Euler(0, -12, 0); p.Chest = new(p.Chest.x, p.Chest.y * .3f + 8, 0); return; }
                    var stand = Pose.Aim(new(0, 1, .03f), Vector3.forward); if (staff) { p.HandR = new(.42f, 1.1f + y * .5f, .26f + c * -.16f); p.Tool = Pose.Aim(new(0, 1, .06f - c * .2f), Vector3.forward); return; }
                    p.HandR = Vector3.Lerp(new(.44f, grip, .22f), Vector3.Lerp(new(.42f, 1.06f + y, .14f - c * .06f), new(.46f, .98f + y, .06f - c * .1f), r), go); p.Tool = Quaternion.Slerp(stand, Quaternion.Slerp(Pose.Aim(new(.02f, .97f, .24f), Vector3.forward), Pose.Aim(new(-.03f, .42f, .9f), Vector3.down), r), go);
                    if (shield >= 0) { p.HandL = Vector3.Lerp(new(-.42f, .98f + y, .14f), new(-.36f, 1.08f + y, .26f + c * .05f), go); p.Shield = Quaternion.Euler(s * 3, Mathf.Lerp(-52, -38, go), 0); } return;
                case "Lance" or "Xyston" or "Dory": if (m.Angry && run > .4f) { p.HandR = new(.4f, 1.1f, .04f + s * .02f); p.Tool = Pose.Aim(new(-.1f, -.05f, .99f), Vector3.down); p.Chest = new(16, 8, 0); } else { p.HandR = new(.46f, 1.02f, .12f); p.Tool = Pose.Aim(new(.05f, Mathf.Lerp(1, .82f, r), .1f + .45f * r), Vector3.forward); } return;
                case "Greatsword" or "Labrys" or "ToolAxe":
                    if (m.Angry) { p.HandR = new(.36f, 1.2f + y, .1f); p.Tool = Pose.Aim(new(.3f, .8f, -.5f), new(0, .5f, .8f)); p.Grip = new(0, -.24f, 0); p.Two = 1; p.Chest = new(p.Chest.x + 4, 20, 0); }
                    else { p.HandR = new(.3f, 1.14f + y, .27f + s * .01f); p.Tool = Pose.Aim(new(.24f, .66f, -.72f), new(0, .72f, .66f)); p.ElbowR = new(.7f, -.6f, -.3f); } return;
                case "Bow": p.HandL = Vector3.Lerp(new(-.42f, .92f + y, .1f), new(-.42f, .98f + y, .12f + c * .1f), go); p.Left = Pose.Aim(new(.05f, Mathf.Lerp(.9f, .55f, go), Mathf.Lerp(.42f, .83f, go)), new(0, -.6f, .7f)); return;
                case "Crossbow": p.HandR = new(.2f, 1.02f + y, .26f); p.Tool = Quaternion.LookRotation(new Vector3(-.62f, m.Angry ? .1f : .42f, .68f), Vector3.up); p.Grip = new(0, -.04f, .34f); p.Two = 1; p.Chest.y *= .4f; return;
            }
        }
        Pose Saddle(in Mood m)
        {
            var p = Pose.Stand; float b = Mathf.Sin(phase * Mathf.PI * 2), breath = Mathf.Sin(clock * 1.5f); p.HandR = new(.12f, 1.08f, .42f); p.HandL = new(-.14f, 1.06f, .42f); p.Hip = new(0, .015f * run * b, 0); p.Chest = new(2 + 12 * run + breath + b * 3 * run, 0, 0); p.Head = new(2 - run * 2, Mathf.Clamp((Mathf.PerlinNoise(own * 91, clock * .23f) - .5f) * 120, -45, 45) * (1 - go), 0); p.Shield = Quaternion.Euler(0, -30, 0); return p;
        }

        // ---------- bones ----------
        Vector3 framePos; Quaternion frameTurn = Quaternion.identity; Vector3 frameRest;
        Vector3 Out(Vector3 p) => framePos + frameTurn * (p - frameRest);
        /// <summary>From the poses of a grown person to the size of this one, measured from the shoulder and from the ground.</summary>
        Vector3 HandAt(int i, Vector3 p) { var rest = Figure.Rest(arm[i]); return Out(rest + (p - new Vector3(i == 0 ? .375f : -.375f, 1.47f, 0)) * armLong); }
        void Solve(in Pose p)
        {
            var f = Figure; if (rides && dying < 0) { framePos = horse.At; frameTurn = Quaternion.Slerp(Quaternion.identity, horse.Turn, .75f); frameRest = f.Rest(f.Find("Body")); }
            var hipAt = Out(f.Rest(hips) + p.Hip * legLong); var hipTurn = frameTurn * Quaternion.Euler(p.HipTurn); f.Set(hips, hipAt, hipTurn); if (seat >= 0) { if (dying < 0) f.Hang(seat, steed, Quaternion.identity); else f.Hang(seat, hips, Quaternion.identity); } f.Hang(chest, hips, Quaternion.Euler(p.Chest)); f.Set(headBone, f.On(chest, f.Rest(headBone)), frameTurn * Quaternion.Euler(p.Head));
            var r = f.Reach(arm[0], fore[0], hand[0], f.On(chest, f.Rest(arm[0])), HandAt(0, p.HandR), frameTurn * p.ElbowR, false); var l = HandAt(1, p.HandL); if (p.Two > 0) l = Vector3.Lerp(l, r + frameTurn * (p.Tool * p.Grip) * (legLong > 1.1f ? 1.4f : 1), p.Two); l = f.Reach(arm[1], fore[1], hand[1], f.On(chest, f.Rest(arm[1])), l, frameTurn * p.ElbowL, false);
            if (thigh[0] >= 0) for (int i = 0; i < 2; i++)
            {
                var t = i == 0 ? p.FootR : p.FootL; float toe = i == 0 ? p.ToeR : p.ToeL, s = i == 0 ? 1 : -1; var rest = f.Rest(foot[i]); var goal = new Vector3(rest.x + (t.x - s * .155f) * legLong, rest.y + (t.y - .11f) * legLong, t.z * legLong); var root = f.On(hips, f.Rest(thigh[i])); f.Reach(thigh[i], shin[i], foot[i], root, goal, Quaternion.Euler(0, p.HipTurn.y * .6f + s * 9, 0) * new Vector3(0, .15f, 1), true);
                f.Turn[foot[i]] = Quaternion.Euler(toe, p.HipTurn.y * .5f + s * 8, 0);
            }
            if (skirt != null) Drape(f);
            if (shield >= 0) { var q = frameTurn * p.Shield; f.Set(shield, l + q * (f.Rest(shield) - f.Rest(hand[1])), q); }
            if (cape >= 0) { float flow = Mathf.Clamp(wind * 9, 0, 58), wave = Mathf.Sin(clock * (4 + wind)) * (3 + wind * 1.4f), lean = Mathf.Max(0, p.Chest.x + p.HipTurn.x); f.Hang(cape, chest, Quaternion.Euler(Mathf.Max(2, flow * .7f + wave - lean * .5f), 0, Mathf.Sin(clock * 1.3f) * 2)); f.Hang(cape2, cape, Quaternion.Euler(flow * .35f + Mathf.Sin(clock * (4 + wind) - 1.2f) * (4 + wind * 1.6f), 0, 0)); }
            if (right) { right.transform.localPosition = r; right.transform.localRotation = frameTurn * p.Tool; } if (left) { left.transform.localPosition = l; left.transform.localRotation = frameTurn * (leftName == "ToolBasket" ? Quaternion.identity : p.Left); }
        }

        /// <summary>A skirt hangs down by itself. The leg in front pushes the front of it ahead, the leg behind pulls its back along, and each side follows the other one half of the way. Who kneels on both knees has it under the shins.</summary>
        void Drape(Figure f)
        {
            var back = Quaternion.Inverse(f.Turn[hips]); Vector3 u0 = back * (f.At[shin[0]] - f.At[thigh[0]]), u1 = back * (f.At[shin[1]] - f.At[thigh[1]]), l0 = back * (f.At[foot[0]] - f.At[shin[0]]), l1 = back * (f.At[foot[1]] - f.At[shin[1]]); float a0 = Ahead(u0), a1 = Ahead(u1), b0 = Ahead(l0), b1 = Ahead(l1), flow = Mathf.Min(14, wind * 2.6f) + Mathf.Sin(clock * (5 + wind)) * Mathf.Min(4, wind);
            float flat = Smooth(50, 80, Vector3.Angle(f.Turn[hips] * Vector3.up, Vector3.up)), k0 = Knee(0, b0), k1 = Knee(1, b1), kneel = Mathf.Max(k0, k1); float Knee(int i, float b) => Smooth(55, 85, -b) * (1 - Smooth(.14f, .3f, f.At[shin[i]].y)) * (1 - flat); // which knees are on the ground
            Vector3 down = f.Turn[hips] * Vector3.down, ahead = f.Turn[hips] * Vector3.forward; float level = new Vector2(down.y, ahead.y).magnitude, tilt = Mathf.Atan2(ahead.y, -down.y) * Mathf.Rad2Deg;
            float Touch(float height, float length) => Mathf.Acos(Mathf.Clamp01(height / (length * level))) * Mathf.Rad2Deg; float Free(float angle, float way, float need) { need *= 1 - flat; return Mathf.Abs(angle + tilt) < need ? way * need - tilt : angle; } // cloth that is too long to hang freely lies down on the ground, and on the calves of those who kneel
            for (int i = 0; i < 2; i++)
            {
                float a = i == 0 ? a0 : a1, b = i == 0 ? b0 : b1, a2 = i == 0 ? a1 : a0, b2 = i == 0 ? b1 : b0, own = i == 0 ? k0 : k1; if (own > 0 && skirt[4] >= 0) f.At[foot[i]] += new Vector3(ahead.x * .2f, -.05f, ahead.z * .2f) * own; // the feet disappear under the cloth
                float side = Mathf.Max(0, Mathf.Asin(Mathf.Clamp(i == 0 ? u0.x : -u1.x, -.7f, .7f) / u0.magnitude) * Mathf.Rad2Deg) * (i == 0 ? .85f : -.85f);
                float front = Mathf.Max(0, a * .85f, a2 * .5f), low = Mathf.Lerp(Mathf.Max(0, b * .9f, b2 * .45f), -82, own), behind = Mathf.Min(-flow * .4f, a * .85f, a2 * .5f), end = Mathf.Max(-84, Mathf.Min(behind * .8f - flow * .6f, b * .82f, b2 * .4f));
                if (flat > 0) { front = Mathf.Lerp(front, Mathf.Max(a0, a1) - 13, flat); behind = Mathf.Lerp(behind, Mathf.Min(a0, a1) + 13, flat); low = Mathf.Lerp(low, Mathf.Max(b0, b1) - 9, flat); end = Mathf.Lerp(end, Mathf.Min(b0, b1) + 9, flat); } // on somebody who lies on the ground the cloth sinks down on the legs
                Hem(skirt[i], skirt[i + 4], front, low, 1, .05f); Hem(skirt[i + 2], skirt[i + 6], behind, end, -1, .05f + (skirt[i + 6] < 0 ? .11f : .19f) * kneel);
                void Hem(int top, int hem, float above, float below, float way, float floor)
                {
                    f.Hang(top, hips, Quaternion.Euler(-Free(above, way, Touch(f.On(hips, f.Rest(top)).y - floor, hem >= 0 ? f.Rest(top).y - f.Rest(hem).y : .35f)), 0, side)); if (hem < 0) return;
                    var p = f.On(top, f.Rest(hem)); below = Free(below, way > 0 && own > .5f ? -1 : way, Touch(p.y - .03f, f.Rest(hem).y - .1f)); if (way < 0) below = Mathf.Lerp(below, 26 - Touch(p.y - .02f, .43f) - tilt, kneel); // behind the feet the wide hem comes down to the ground
                    f.Set(hem, p, f.Turn[hips] * Quaternion.Euler(-below, 0, side));
                }
            }
        }
        static float Ahead(Vector3 v) => Mathf.Atan2(v.z, -v.y) * Mathf.Rad2Deg;

        /// <summary>Decides what is in which hand and on the back.</summary>
        void Hold(in Mood m, in Pose p)
        {
            string tool = act == Act.Douse && round > .47f ? "ToolBucket" : act == Act.Dip && round > .5f ? "ToolBucketFull" : m.Tool, arms = act == Act.Throw && round is > .3f and < .95f ? null : m.Weapon; bool busy = tool != null || m.Load != null || act is Act.Pray or Act.Berries or Act.Haul; string r = tool != null ? InLeft(tool) ? null : tool : busy || InLeft(arms) ? null : arms, l = tool != null && InLeft(tool) ? tool : !busy && InLeft(arms) ? arms : null;
            Give(ref right, ref rightName, r, SizeOf(r)); Give(ref left, ref leftName, l, SizeOf(l)); Give(ref back, ref backName, busy && arms == "Bow" ? "Bow" : null, .85f); Give(ref load, ref loadName, m.Load == "Push" ? null : m.Load, m.Load == "LoadWater" ? .92f : .8f);
        }

        void Things(in Mood m, in Pose p)
        {
            var f = Figure; if (back) { back.transform.localPosition = f.On(chest, f.Rest(chest) + new Vector3(-.05f, .22f, Mathf.LerpUnclamped(-.25f, -.36f, Mathf.InverseLerp(.22f, .375f, f.Rest(arm[0]).x)))); back.transform.localRotation = f.Turn[chest] * Pose.Aim(new(.55f, .83f, 0), Vector3.back); }
            if (load)
            {
                var t = load.transform; var s = f.Rest(arm[0]); switch (loadName) // on the shoulder, on both, or between the hands
                {
                    case "LoadWood" or "LoadCloth": t.localPosition = f.On(chest, new Vector3(s.x + .06f, s.y + .1f + s.x * .3f, .04f)); t.localRotation = f.Turn[chest] * Quaternion.Euler(-7, 84, 0); break;
                    case "LoadWater": t.localPosition = f.On(chest, new Vector3(0, s.y + .13f, -.08f)); t.localRotation = Quaternion.Euler(0, now.Chest.y * .5f, Mathf.Sin(phase * Mathf.PI * 4) * 3 * go); break;
                    default: t.localPosition = (f.At[hand[0]] + f.At[hand[1]]) * .5f + new Vector3(0, loadName is "LoadFood" or "LoadBread" ? -.25f : loadName is "LoadAle" or "LoadWine" ? -.3f : -.07f, loadName is "LoadFood" or "LoadBread" ? .05f : .03f); t.localRotation = Quaternion.Euler(-6, 0, 0); break;
                }
            }
            if (act == Act.Haul) { var top = f.At[hand[0]].y > f.At[hand[1]].y ? 0 : 1; Vector3 high = transform.TransformPoint(f.At[hand[top]]), low = transform.TransformPoint(f.At[hand[1 - top]]); Thread(Get(ref rope, "Rope"), low, high, 1.3f); Thread(Get(ref line, "Rope"), high, m.Focus, 1.3f); } else if (act != Act.Fish) { Away(rope); Away(line); }
            if (act == Act.Fish && right) Angling(m); else Away(fish);
            bool bow = leftName == "Bow"; if (bow)
            {
                var b = left.transform; Vector3 a1 = b.TransformPoint(new(0, .8f, -.28f)), a2 = b.TransformPoint(new(0, -.8f, -.28f)), mid = Vector3.Lerp((a1 + a2) * .5f, transform.TransformPoint(f.At[hand[0]]), act == Act.Shoot && round is < .3f or > .97f ? Mathf.Clamp01(p.Draw * 4) : 0); Thread(Get(ref stringA, "BowString"), a1, mid, 1.6f); Thread(Get(ref stringB, "BowString"), a2, mid, 1.6f);
                if (act == Act.Shoot && round is < .3f or > .74f) { var t = Get(ref arrow, "Arrow"); Vector3 tail = f.At[hand[0]], aim = round is < .3f or > .97f ? f.At[hand[1]] + new Vector3(.02f, .03f, 0) - tail : new Vector3(-.3f, .5f, .6f); var way = aim.normalized; t.localPosition = tail + way * .46f; t.localRotation = Quaternion.LookRotation(way); t.localScale = Vector3.one * .92f; } else Away(arrow);
            }
            else { Away(stringA); Away(stringB); if (!(act == Act.Fight)) Away(arrow); }
        }

        /// <summary>The line, the float and the fish.</summary>
        void Angling(in Mood m)
        {
            Vector3 tip = right.transform.TransformPoint(new(0, 2.5f, 0)), water = m.Focus, end; float t = round; bool caught = false; if (t < .085f) end = tip + Vector3.down * .7f; else if (t < .16f) { float k = (t - .085f) / .075f; end = Vector3.Lerp(tip, water, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.6f); } else if (t < .77f) end = water + Vector3.up * (.05f + Mathf.Sin(clock * 2.4f) * .05f - (t > .72f ? .22f * Mathf.Abs(Mathf.Sin(t * 240)) : 0));
            else if (t < .97f) { float k = Mathf.SmoothStep(0, 1, (t - .77f) / .13f); end = Vector3.Lerp(water, transform.TransformPoint(Figure.At[hand[1]]), k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.8f); caught = true; } else end = tip + Vector3.down * .7f;
            Thread(Get(ref line, "BowString"), tip, end, 1.4f); if (caught) { var g = Get(ref fish, "Fish"); g.position = end; g.rotation = Quaternion.Euler(-70 + Mathf.Sin(clock * 26) * 22, clock * 40, 0); g.localScale = Vector3.one * 1.25f; } else Away(fish);
        }

        // ---------- the end ----------
        protected override void Fall(float t)
        {
            var p = Moves.Falls[(int)(own * 2.99f)].At(t); if (rides) { float way = own > .5f ? 1 : -1, k = Mathf.Clamp01(t / .7f); horse.Fall(t, way); frameRest = mount; framePos = Vector3.Lerp(mount + new Vector3(0, 0, 0), new Vector3(way * 2.5f, 0, .5f), k * (2 - k)); framePos.y = Mathf.Lerp(mount.y, 0, k * k); frameTurn = Quaternion.Euler(0, 0, -way * 25 * Mathf.Sin(k * Mathf.PI)); }
            if (fade < 1 || t < .14f) p = Pose.Lerp(now, p, Mathf.Clamp01(t / .14f)); p.Two = 0; if (load) { Destroy(load); load = null; } Solve(p); foreach (var x in new[] { rope, line, stringA, stringB, fish, arrow }) Away(x);
        }
    }
}
