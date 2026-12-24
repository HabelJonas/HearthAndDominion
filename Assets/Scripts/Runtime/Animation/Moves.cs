using UnityEngine;
using static HearthAndDominion.Ease;

namespace HearthAndDominion
{
    /// <summary>All the movements people know: walking, carrying, working, fighting and falling.</summary>
    public static class Moves
    {
        static readonly Pose S = Pose.Stand;
        static Clip Loop(float seconds, float[] hits, params (float, Ease, Pose)[] keys) => new(seconds, hits, keys);
        static float[] H(params float[] t) => t;

        // ---------- walking and running ----------
        /// <summary>Metres that one round of both legs covers.</summary>
        public static float Stride(float run) => Mathf.Lerp(1.5f, 2.75f, run);
        public static Pose Walk(float phase, float run)
        {
            var p = S; float half = Mathf.Lerp(.60f, .34f, run) * Stride(run) * .5f, on = Mathf.Lerp(.60f, .34f, run), c = Mathf.Cos(phase * Mathf.PI * 2), up = -Mathf.Cos((phase - Mathf.Lerp(0, .17f, run)) * Mathf.PI * 4);
            Foot(phase, .13f, out p.FootR, out p.ToeR); Foot(phase + .5f, -.13f, out p.FootL, out p.ToeL); p.Hip = new Vector3(-Mathf.Sin(phase * Mathf.PI * 2) * .03f * (1 - run), Mathf.Lerp(-.045f + up * .022f, -.075f + up * .055f, run), 0);
            p.HipTurn = new Vector3(Mathf.Lerp(1, 5, run), -Mathf.Lerp(7, 11, run) * c, Mathf.Sin(phase * Mathf.PI * 2) * 2.5f); p.Chest = new Vector3(Mathf.Lerp(2, 9, run), Mathf.Lerp(13, 21, run) * c, -Mathf.Sin(phase * Mathf.PI * 2) * 2); p.Head = new Vector3(Mathf.Lerp(2, 5, run), 0, 0); p.HandR = Arm((1 - c) * .5f, 1); p.HandL = Arm((1 + c) * .5f, -1); p.ElbowR = new(.35f, -.2f, -1); p.ElbowL = new(-.35f, -.2f, -1); return p;

            Vector3 Arm(float s, float side) { var q = Vector3.Lerp(Vector3.Lerp(new(.43f, .86f, -.24f), new(.37f, .95f, .32f), s), Vector3.Lerp(new(.46f, 1.02f, -.2f), new(.27f, 1.27f, .4f), s), run); q.x *= side; q.y += p.Hip.y; return q; }
            void Foot(float t, float x, out Vector3 at, out float toe)
            {
                t -= Mathf.Floor(t); float lift = Mathf.Lerp(.05f, .11f, run); if (t < on) { float u = t / on, off = Mathf.Clamp01((u - .6f) / .4f); off *= off; at = new Vector3(x, .11f + lift * off, Mathf.Lerp(half, -half, u)); toe = Mathf.Lerp(Mathf.Lerp(-16, -4, run), 0, u * 5) + 38 * off; return; }
                float w = (t - on) / (1 - on), e = Mathf.Lerp(w, w * w * (3 - 2 * w), .75f); at = new Vector3(x, .11f + lift * (1 - w) * (1 - w) + Mathf.Sin(Mathf.PI * Mathf.Pow(w, .8f)) * Mathf.Lerp(.1f, .3f, run), Mathf.Lerp(-half, half, e) - Mathf.Sin(w * Mathf.PI) * .1f * run); toe = Mathf.Lerp(38, Mathf.Lerp(-16, -4, run), Mathf.SmoothStep(0, 1, w * 1.15f)) + Mathf.Sin(w * Mathf.PI) * 24 * run;
            }
        }

        /// <summary>Standing: breathing, shifting the weight and looking around. Everyone does it in their own time.</summary>
        public static Pose Idle(float time, float own)
        {
            float a = time * 1.5f + own * 40, w = Mathf.Sin(time * .31f + own * 17), side = Mathf.Clamp(w * 2.2f, -1, 1), breath = Mathf.Sin(a); var p = S; p.Hip = new(side * .055f, -.015f - Mathf.Abs(side) * .012f, 0); p.HipTurn = new(0, side * 4, side * 2.6f); p.Chest = new(1 + breath * 1.1f, -side * 5, -side * 2.6f);
            float look = Mathf.PerlinNoise(own * 91, time * .23f) - .5f; p.Head = new(2 + breath * .6f, Mathf.Clamp(look * 130, -48, 48), side * 2); p.HandR += new Vector3(side * .03f, breath * .008f, .02f); p.HandL += new Vector3(side * .03f, breath * .008f, .02f); return p;
        }

        // ---------- work ----------
        static readonly Pose Wide = S.Feet(-.24f, .2f, .27f, -.18f, 0, 12);
        /// <summary>The axe goes far back over the shoulder and bites into the trunk from the side.</summary>
        public static readonly Clip Chop = Loop(1.3f, H(.5f),
            (0, Soft, Wide.At(0, -.05f, 0).Hips(0, 12).Bend(9, 8).Look(10).R(.24f, 1, .3f).Hold(.12f, .42f, .9f, -.8f, -.4f, .3f).Both(0, -.3f, 0)),
            (.33f, Soft, Wide.At(.06f, -.03f, -.06f).Hips(0, 28).Bend(-4, 36, 4).Look(8, -4).R(.5f, 1.46f, -.06f).Hold(.55f, .6f, -.58f, -.2f, .7f, .6f).Both(0, -.32f, 0)),
            (.4f, Soft, Wide.At(.07f, -.04f, -.07f).Hips(0, 31).Bend(-6, 40, 5).Look(8, -4).R(.52f, 1.5f, -.12f).Hold(.55f, .42f, -.72f, -.2f, .8f, .5f).Both(0, -.32f, 0)),
            (.5f, In, Wide.At(-.03f, -.12f, .06f).Hips(4, -12).Bend(20, -20, -4).Look(16).R(.12f, .98f, .28f).Hold(-.14f, -.06f, 1, -.9f, -.42f, 0).Both(0, -.3f, 0)),
            (.57f, Out, Wide.At(-.03f, -.13f, .06f).Hips(4, -14).Bend(21, -23, -4).Look(16).R(.1f, .96f, .27f).Hold(-.18f, -.07f, 1, -.9f, -.42f, 0).Both(0, -.3f, 0)),
            (.76f, Soft, Wide.At(0, -.06f, -.03f).Hips(0, 2).Bend(10, -4).Look(12).R(.18f, .98f, .16f).Hold(.02f, .18f, .98f, -.85f, -.4f, .2f).Both(0, -.3f, 0)),
            (1, Soft, Wide.At(0, -.05f, 0).Hips(0, 12).Bend(9, 8).Look(10).R(.24f, 1, .3f).Hold(.12f, .42f, .9f, -.8f, -.4f, .3f).Both(0, -.3f, 0)));

        static readonly Pose Firm = S.Feet(-.27f, .12f, .27f, -.1f);
        static Clip Over(float seconds, float power, float low, float twist) => Loop(seconds, H(.5f),
            (0, Soft, Firm.At(0, -.05f, 0).Bend(14, twist * .3f).Look(18).R(.1f, .96f, .34f).Hold(0, .3f, .95f, 0, -.95f, .3f).Both(0, -.3f, 0)),
            (.2f, Soft, Firm.At(0, -.03f, -.02f).Bend(2, twist).Look(8).R(.16f, 1.45f, .3f).Hold(.05f, .9f, .1f, 0, -.1f, 1).Both(0, -.3f, 0)),
            (.38f, Soft, Firm.At(0, .01f, -.06f).Hips(-4, twist * .4f).Bend(-13 * power, twist).Look(-2).R(.13f, 1.92f, -.02f).Hold(.05f, .28f, -.95f, 0, .95f, .28f).Both(-.02f, -.3f, 0)),
            (.5f, In, Firm.At(0, -.17f * power, .07f).Hips(10, -twist * .3f).Bend(30 * power, -twist * .5f).Look(34).R(.09f, low, .4f).Hold(0, -.2f, .98f, 0, -.98f, -.2f).Both(0, -.32f, 0)),
            (.56f, Out, Firm.At(0, -.16f * power, .06f).Hips(10, -twist * .3f).Bend(29 * power, -twist * .5f).Look(34).R(.09f, low + .05f, .38f).Hold(0, -.1f, .99f, 0, -.99f, -.1f).Both(0, -.32f, 0)),
            (.74f, Soft, Firm.At(0, -.1f, .0f).Hips(6, 0).Bend(22, 0).Look(28).R(.1f, .84f, .26f).Hold(0, .05f, 1, 0, -1, .05f).Both(0, -.3f, 0)),
            (1, Soft, Firm.At(0, -.05f, 0).Bend(14, twist * .3f).Look(18).R(.1f, .96f, .34f).Hold(0, .3f, .95f, 0, -.95f, .3f).Both(0, -.3f, 0)));
        /// <summary>Straight down on a trunk that lies on the ground, and the pickaxe on rock, once from the left and once from the right.</summary>
        public static readonly Clip Split = Over(1.35f, 1.05f, .74f, 6), MineA = Over(1.45f, 1, .92f, 16), MineB = Over(1.35f, 1.05f, .82f, -14);

        static readonly Pose Easy = S.Feet(-.18f, .16f, .2f, -.1f, 0, 8).L(-.27f, 1.02f, .3f);
        /// <summary>Picks up here, down there, and drops the berries into the basket on the left arm.</summary>
        public static readonly Clip Berries = Loop(2.6f, H(.24f, .72f),
            (0, Soft, Easy.At(0, -.03f, 0).Bend(12, -16).Look(30, -24).R(-.14f, 1.12f, .36f)),
            (.18f, Soft, Easy.At(.03f, -.04f, .04f).Hips(6, 2).Bend(18, 10).Look(20, 10).R(.24f, 1.12f, .66f)),
            (.26f, Out, Easy.At(.02f, -.04f, .02f).Hips(5, 4).Bend(14, 14).Look(20, 10).R(.24f, 1.16f, .54f)),
            (.44f, Soft, Easy.At(0, -.03f, 0).Bend(13, -16).Look(32, -24).R(-.15f, 1.1f, .35f)),
            (.5f, Soft, Easy.At(0, -.04f, 0).Bend(14, -14).Look(32, -20).R(-.12f, 1.12f, .37f)),
            (.67f, Soft, Easy.At(-.02f, -.16f, .04f).Hips(16, 0).Bend(28, 4).Look(42, -4).R(.05f, .66f, .66f)),
            (.75f, Out, Easy.At(-.02f, -.15f, .02f).Hips(15, 0).Bend(26, 6).Look(42, -4).R(.07f, .72f, .56f)),
            (.94f, Soft, Easy.At(0, -.04f, 0).Bend(13, -16).Look(30, -24).R(-.15f, 1.1f, .35f)),
            (1, Soft, Easy.At(0, -.03f, 0).Bend(12, -16).Look(30, -24).R(-.14f, 1.12f, .36f)));

        static readonly Pose Row = S.Feet(-.2f, .24f, .22f, -.2f, 0, 14);
        /// <summary>The hoe comes down and is drawn towards the feet.</summary>
        public static readonly Clip Hoe = Loop(1.5f, H(.46f),
            (0, Soft, Row.At(0, -.1f, -.02f).Hips(8, 0).Bend(24, -4).Look(38).R(.2f, 1, .04f).Hold(0, -.76f, .65f, 0, -.65f, -.76f).Both(0, .42f, 0)),
            (.3f, Soft, Row.At(0, -.04f, -.05f).Hips(2, 6).Bend(6, 10).Look(28).R(.24f, 1.18f, .06f).Hold(.03f, .12f, .99f, 0, -.99f, .12f).Both(0, .42f, 0)),
            (.36f, Soft, Row.At(0, -.04f, -.05f).Hips(2, 7).Bend(4, 12).Look(28).R(.25f, 1.2f, .04f).Hold(.03f, .2f, .98f, 0, -.98f, .2f).Both(0, .42f, 0)),
            (.46f, In, Row.At(0, -.13f, .05f).Hips(9, -4).Bend(28, -8).Look(38).R(.18f, .96f, .3f).Hold(0, -.7f, .71f, 0, -.71f, -.7f).Both(0, .42f, 0)),
            (.54f, Out, Row.At(0, -.13f, .05f).Hips(9, -4).Bend(29, -8).Look(38).R(.18f, .95f, .29f).Hold(0, -.71f, .7f, 0, -.7f, -.71f).Both(0, .42f, 0)),
            (.88f, Soft, Row.At(0, -.1f, -.03f).Hips(8, 0).Bend(24, -2).Look(38).R(.2f, 1.01f, .02f).Hold(0, -.77f, .64f, 0, -.64f, -.77f).Both(0, .42f, 0)),
            (1, Soft, Row.At(0, -.1f, -.02f).Hips(8, 0).Bend(24, -4).Look(38).R(.2f, 1, .04f).Hold(0, -.76f, .65f, 0, -.65f, -.76f).Both(0, .42f, 0)));

        static readonly Pose Mow = S.Feet(-.3f, .14f, .28f, -.08f);
        /// <summary>A long even sweep from the right to the left with the whole body.</summary>
        public static readonly Clip Scythe = Loop(1.9f, H(.42f),
            (0, Soft, Mow.At(.07f, -.09f, 0).Hips(5, 20).Bend(18, 32, 2).Look(34, 12).R(.42f, .94f, .16f).Hold(.7f, -.64f, .32f, -.3f, .02f, .95f).Both(0, -.42f, 0)),
            (.14f, Soft, Mow.At(.08f, -.1f, 0).Hips(5, 23).Bend(19, 36, 2).Look(34, 14).R(.44f, .93f, .12f).Hold(.76f, -.62f, .2f, -.15f, .02f, .98f).Both(0, -.42f, 0)),
            (.42f, In, Mow.At(0, -.12f, .04f).Hips(8, 0).Bend(24, 0).Look(38).R(.18f, .9f, .32f).Hold(.1f, -.68f, .73f, -.98f, -.05f, .1f).Both(0, -.42f, 0)),
            (.6f, Out, Mow.At(-.07f, -.1f, .02f).Hips(5, -18).Bend(18, -34, -2).Look(34, -14).R(-.06f, .93f, .32f).Hold(-.52f, -.64f, .57f, -.76f, .04f, -.65f).Both(0, -.42f, 0)),
            (.68f, Soft, Mow.At(-.07f, -.09f, .01f).Hips(4, -19).Bend(17, -36, -2).Look(34, -14).R(-.07f, .95f, .31f).Hold(-.56f, -.6f, .56f, -.72f, .04f, -.68f).Both(0, -.42f, 0)),
            (.86f, Soft, Mow.At(0, -.06f, 0).Hips(3, 2).Bend(14, 4).Look(34, 4).R(.2f, 1.04f, .26f).Hold(.2f, -.5f, .84f, -.9f, .1f, .3f).Both(0, -.42f, 0)),
            (1, Soft, Mow.At(.07f, -.09f, 0).Hips(5, 20).Bend(18, 32, 2).Look(34, 12).R(.42f, .94f, .16f).Hold(.7f, -.64f, .32f, -.3f, .02f, .95f).Both(0, -.42f, 0)));

        /// <summary>Hand over hand at a rope that comes down from above.</summary>
        public static Pose Haul(float t)
        {
            float a = t * Mathf.PI * 2, c = Mathf.Cos(a), s = Mathf.Abs(Mathf.Sin(a)); return Firm.At(c * .02f, -.05f - .07f * s, -.03f - .04f * s).Hips(-3, c * -8).Bend(3 + 9 * s, c * -12, c * 4).Look(-4 + 10 * s).R(.05f + .05f * (1 - c) * .5f, 1.36f + .46f * c, .4f - .06f * c).L(-.05f - .05f * (1 + c) * .5f, 1.36f - .46f * c, .4f + .06f * c).Elbows(.8f, -.5f, -.3f);
        }

        static readonly Pose Angler = S.Feet(-.16f, .18f, .2f, -.14f);
        static readonly Pose Wait = Angler.At(0, -.03f, 0).Bend(3, 8).Look(16).R(.17f, 1.04f, .34f).Hold(0, .4f, .92f, 0, -.92f, .4f).Both(0, -.27f, 0);
        /// <summary>Casts, waits, and pulls a fish out of the water. The parts are used by the line and the fish as well.</summary>
        public static readonly Clip Fish = Loop(7.5f, H(.77f),
            (0, Soft, Wait), (.05f, Soft, Angler.At(0, -.02f, -.06f).Hips(0, 12).Bend(-8, 20).Look(4).R(.34f, 1.5f, .02f).Hold(.12f, .75f, -.65f, 0, .65f, .75f).Both(0, -.27f, 0)), (.085f, In, Angler.At(0, -.06f, .07f).Hips(3, -6).Bend(13, -6).Look(12).R(.14f, 1.26f, .5f).Hold(0, .22f, .97f, 0, -.97f, .22f).Both(0, -.27f, 0)),
            (.15f, Soft, Wait), (.45f, Soft, Wait.Bend(4, 4).Look(18, -10)), (.74f, Soft, Wait), (.76f, Soft, Wait.At(0, -.05f, .03f).Bend(8, 6).R(.17f, .98f, .38f)),
            (.8f, Out, Angler.At(0, -.1f, -.1f).Hips(-6, 6).Bend(-12, 8).Look(4).R(.2f, 1.3f, .2f).Hold(0, .94f, .3f, 0, -.3f, .94f).Both(0, -.27f, 0)), (.9f, Soft, Angler.At(0, -.05f, -.03f).Bend(2, 0).Look(20, -8).R(.24f, 1.2f, .22f).Hold(.05f, .93f, .36f, 0, -.36f, .93f).L(-.1f, 1.15f, .5f)), (.95f, Soft, Angler.At(0, -.04f, 0).Bend(8, -18).Look(30, -30).R(.24f, 1.12f, .24f).Hold(.05f, .85f, .5f, 0, -.5f, .85f).L(-.36f, .8f, .16f)), (1, Soft, Wait));

        /// <summary>Two or three quick taps and one strong blow, the left hand holds the nail.</summary>
        static Clip Nail(float seconds, Pose body, Vector3 up, Vector3 on, bool down)
        {
            Pose Arm(float k) { var p = body; p.HandR = Vector3.LerpUnclamped(on, up, k); p.Tool = Quaternion.SlerpUnclamped(down ? Pose.Aim(new(-.1f, .12f, .98f), new(0, -1, .1f)) : Pose.Aim(new(-.34f, .88f, .32f), new(0, -.3f, .95f)), down ? Pose.Aim(new(.12f, .68f, -.72f), new(0, .72f, .68f)) : Pose.Aim(new(.12f, .6f, -.78f), new(0, .78f, .6f)), k); p.Chest += new Vector3(-7 * k, 13 * k, 0); p.Hip += Vector3.down * (.03f * (1 - k)); return p; }
            return Loop(seconds, H(.2f, .44f, .7f), (0, Soft, Arm(.3f)), (.11f, Soft, Arm(.75f)), (.2f, In, Arm(0)), (.33f, Out, Arm(.7f)), (.44f, In, Arm(0)), (.6f, Out, Arm(1.08f)), (.7f, In, Arm(-.04f)), (.86f, Soft, Arm(.25f)), (1, Soft, Arm(.3f)));
        }
        static readonly Pose Wall = S.Feet(-.2f, .2f, .22f, -.14f);
        public static readonly Clip Hammer = Nail(1.55f, Wall.At(0, -.04f, .02f).Bend(8, -4).Look(8, -4).L(-.08f, 1.34f, .56f), new(.44f, 1.34f, .06f), new(.3f, .98f, .42f), false),
            HammerHigh = Nail(1.7f, Wall.Feet(-.17f, .16f, .2f, -.04f, 26, 30).At(0, .05f, .04f).Bend(-5, -4).Look(-28, -4).L(-.1f, 1.9f, .44f), new(.42f, 1.72f, .02f), new(.28f, 1.46f, .4f), false),
            HammerLow = Nail(1.45f, S.Feet(-.2f, .3f, .2f, -.36f, 0, 62).At(0, -.4f, 0).Hips(6, 0).Bend(20, -4).Look(36, -6).L(-.1f, .24f, .62f), new(.42f, 1.02f, .16f), new(.14f, .36f, .46f), true);

        static readonly Pose Kneel = S.Feet(-.17f, .26f, .19f, -.4f, 0, 66).At(0, -.42f, 0).Hips(8, 0);
        /// <summary>On one knee beside the animal, with long cuts of the knife.</summary>
        public static readonly Clip Butcher = Loop(1.7f, H(.3f, .8f),
            (0, Soft, Kneel.Bend(28, 6).Look(44).R(.2f, .5f, .28f).Hold(-.1f, -.5f, .85f, 0, -.85f, -.5f).L(-.14f, .38f, .56f)), (.3f, In, Kneel.Bend(33, -8).Look(46).R(.02f, .32f, .6f).Hold(-.3f, -.6f, .74f, 0, -.8f, -.6f).L(-.18f, .36f, .54f)), (.5f, Out, Kneel.Bend(27, 10).Look(44).R(.26f, .42f, .34f).Hold(-.5f, -.4f, .76f, 0, -.9f, -.4f).L(-.2f, .42f, .46f)),
            (.8f, In, Kneel.Bend(34, -10).Look(48).R(-.04f, .3f, .5f).Hold(-.6f, -.5f, .6f, 0, -.8f, -.6f).L(-.22f, .4f, .5f)), (1, Soft, Kneel.Bend(28, 6).Look(44).R(.2f, .5f, .28f).Hold(-.1f, -.5f, .85f, 0, -.85f, -.5f).L(-.14f, .38f, .56f)));

        // ---------- workshops ----------
        /// <summary>The loaf goes deep into the oven on a long board, and the board comes back empty.</summary>
        public static readonly Clip Bake = Loop(3.4f, H(.34f),
            (0, Soft, Firm.At(0, -.05f, -.05f).Hips(0, 16).Bend(6, 18).Look(6, -10).R(.34f, 1, -.02f).Hold(-.1f, .06f, 1, 0, 1, 0).Both(0, .62f, 0)), (.2f, Soft, Firm.At(0, -.06f, -.09f).Hips(0, 20).Bend(4, 24).Look(4, -14).R(.38f, 1.02f, -.16f).Hold(-.12f, .05f, 1, 0, 1, 0).Both(0, .62f, 0)),
            (.34f, In, Firm.At(0, -.12f, .14f).Hips(8, -8).Bend(20, -18).Look(8).R(.14f, 1.02f, .5f).Hold(-.03f, .03f, 1, 0, 1, 0).Both(0, .5f, 0)), (.42f, Out, Firm.At(0, -.12f, .15f).Hips(8, -8).Bend(21, -18).Look(8).R(.14f, 1.07f, .48f).Hold(-.03f, -.02f, 1, 0, 1, 0).Both(0, .5f, 0)),
            (.6f, Soft, Firm.At(0, -.05f, -.07f).Hips(0, 16).Bend(5, 20).Look(6, -8).R(.36f, 1, -.1f).Hold(-.1f, .1f, 1, 0, 1, 0).Both(0, .62f, 0)), (.8f, Soft, Firm.At(0, -.05f, -.02f).Hips(0, 34).Bend(12, 30).Look(16, 6).R(.4f, .92f, .04f).Hold(.42f, -.12f, .9f, 0, 1, 0).Both(0, .58f, 0)), (1, Soft, Firm.At(0, -.05f, -.05f).Hips(0, 16).Bend(6, 18).Look(6, -10).R(.34f, 1, -.02f).Hold(-.1f, .06f, 1, 0, 1, 0).Both(0, .62f, 0)));
        /// <summary>The heels of both hands push into the dough, fold it, and push again.</summary>
        public static readonly Clip Knead = Loop(1.5f, H(.24f, .74f),
            (0, Soft, Firm.At(0, -.04f, -.02f).Bend(14, 6).Look(26).R(.18f, 1.06f, .42f).L(-.16f, 1.04f, .44f)), (.24f, In, Firm.At(.02f, -.09f, .06f).Hips(5, 0).Bend(27, 8).Look(30).R(.11f, .97f, .6f).L(-.07f, .97f, .57f)), (.48f, Soft, Firm.At(0, -.04f, -.02f).Bend(15, -5).Look(26).R(.2f, 1.1f, .4f).L(-.2f, 1.1f, .4f)),
            (.74f, In, Firm.At(-.02f, -.09f, .06f).Hips(5, 0).Bend(27, -8).Look(30).R(.06f, .97f, .57f).L(-.12f, .97f, .6f)), (1, Soft, Firm.At(0, -.04f, -.02f).Bend(14, 6).Look(26).R(.18f, 1.06f, .42f).L(-.16f, 1.04f, .44f)));
        static Pose Paddle(float x, float z, float lean, float turn) => Firm.At(x * .1f, -.05f, z * .08f).Hips(2, turn * .4f).Bend(12 + lean, turn).Look(24).R(.12f + x * .16f, 1.5f, .42f + z * .13f).Hold(-x * .3f, -.92f, .3f - z * .24f, 0, .3f, .92f).Both(0, .46f, 0);
        /// <summary>Both hands lead the paddle round and round.</summary>
        public static readonly Clip Stir = Loop(2.6f, H(.3f, .8f), (0, Even, Paddle(1, 0, 2, 12)), (.14f, Even, Paddle(.7f, .7f, 5, 7)), (.27f, Even, Paddle(0, 1, 8, 0)), (.4f, Even, Paddle(-.7f, .7f, 6, -8)), (.52f, Even, Paddle(-1, 0, 3, -12)), (.64f, Even, Paddle(-.7f, -.7f, -1, -7)), (.76f, Even, Paddle(0, -1, -3, 2)), (.88f, Even, Paddle(.7f, -.7f, -1, 8)), (1, Even, Paddle(1, 0, 2, 12)));
        static readonly Pose Merry = S.Feet(-.14f, .02f, .14f, .02f).Elbows(.9f, -.2f, -.4f);
        /// <summary>One foot after the other goes down into the grapes.</summary>
        public static readonly Clip Tread = Loop(1.25f, H(.24f, .74f),
            (0, Soft, Merry.At(-.06f, -.03f, 0).Hips(0, 6, 3).Bend(4, -6, -4).Look(12, 6).Lift(0, .3f).R(.46f, 1.06f, .16f).L(-.44f, 1.14f, .18f)), (.24f, In, Merry.At(0, -.1f, .02f).Hips(3, 0).Bend(8, 0).Look(18).R(.45f, 1, .18f).L(-.45f, 1, .18f)), (.5f, Soft, Merry.At(.06f, -.03f, 0).Hips(0, -6, -3).Bend(4, 6, 4).Look(12, -6).Lift(.3f, 0).R(.44f, 1.14f, .18f).L(-.46f, 1.06f, .16f)),
            (.74f, In, Merry.At(0, -.1f, .02f).Hips(3, 0).Bend(8, 0).Look(18).R(.45f, 1, .18f).L(-.45f, 1, .18f)), (1, Soft, Merry.At(-.06f, -.03f, 0).Hips(0, 6, 3).Bend(4, -6, -4).Look(12, 6).Lift(0, .3f).R(.46f, 1.06f, .16f).L(-.44f, 1.14f, .18f)));
        /// <summary>The shuttle goes from one hand to the other and back, and after every time the thread is beaten up.</summary>
        public static readonly Clip Weave = Loop(3, H(.36f, .86f),
            (0, Soft, Firm.Bend(3, 14).Look(4, 8).R(.44f, 1.28f, .42f).L(-.3f, 1.22f, .44f)), (.18f, Soft, Firm.Bend(4, -10).Look(4, -10).R(.02f, 1.34f, .58f).L(-.36f, 1.28f, .46f)), (.28f, Soft, Firm.At(0, -.05f, 0).Bend(8, -4).Look(8).R(.2f, 1.2f, .5f).L(-.22f, 1.2f, .5f)), (.36f, In, Firm.At(0, 0, .03f).Bend(-3, 0).Look(-6).R(.2f, 1.6f, .52f).L(-.22f, 1.6f, .52f)),
            (.5f, Soft, Firm.Bend(3, -14).Look(4, -8).R(.3f, 1.22f, .44f).L(-.44f, 1.28f, .42f)), (.68f, Soft, Firm.Bend(4, 10).Look(4, 10).R(.36f, 1.28f, .46f).L(-.02f, 1.34f, .58f)), (.78f, Soft, Firm.At(0, -.05f, 0).Bend(8, 4).Look(8).R(.22f, 1.2f, .5f).L(-.2f, 1.2f, .5f)), (.86f, In, Firm.At(0, 0, .03f).Bend(-3, 0).Look(-6).R(.22f, 1.6f, .52f).L(-.2f, 1.6f, .52f)), (1, Soft, Firm.Bend(3, 14).Look(4, 8).R(.44f, 1.28f, .42f).L(-.3f, 1.22f, .44f)));
        /// <summary>On one knee beside the sheep: one hand holds it, the other one cuts along its side.</summary>
        public static readonly Clip Shear = Loop(1.5f, H(.3f, .62f),
            (0, Soft, Kneel.Bend(16, 8).Look(30).R(.3f, .86f, .3f).Hold(-.4f, -.1f, .9f, 0, 1, 0).L(-.2f, .96f, .5f)), (.3f, Soft, Kneel.Bend(20, -2).Look(32).R(.12f, .8f, .5f).Hold(-.5f, -.2f, .85f, 0, 1, 0).L(-.2f, .96f, .5f)), (.45f, Soft, Kneel.Bend(17, 4).Look(31).R(.24f, .72f, .38f).Hold(-.4f, -.1f, .9f, 0, 1, 0).L(-.22f, .95f, .5f)), (.62f, Soft, Kneel.Bend(22, -4).Look(34).R(.08f, .66f, .52f).Hold(-.5f, -.2f, .85f, 0, 1, 0).L(-.22f, .95f, .5f)), (1, Soft, Kneel.Bend(16, 8).Look(30).R(.3f, .86f, .3f).Hold(-.4f, -.1f, .9f, 0, 1, 0).L(-.2f, .96f, .5f)));

        // ---------- fire ----------
        static readonly Pose Hasty = S.Feet(-.2f, .3f, .22f, -.2f, 0, 14);
        /// <summary>The bucket goes over the rim, dips into the water and comes up full.</summary>
        public static readonly Clip Dip = Loop(1.25f, H(.46f),
            (0, Soft, Hasty.At(0, -.03f, 0).Bend(6, 6).Look(16).R(.4f, .92f, .3f).Hold(0, 1, 0, 0, 0, 1)), (.26f, Soft, Hasty.At(0, -.05f, .06f).Hips(6, -4).Bend(16, -10).Look(34).R(.24f, 1.36f, .66f).Hold(0, .95f, .3f, 0, -.3f, .95f).Both(0, -.42f, .2f)),
            (.46f, In, Hasty.At(0, -.16f, .1f).Hips(14, -6).Bend(34, -12).Look(48).R(.16f, .98f, .8f).Hold(0, .5f, .86f, 0, -.86f, .5f).Both(0, -.4f, .18f)), (.58f, Out, Hasty.At(0, -.15f, .08f).Hips(13, -4).Bend(32, -8).Look(46).R(.16f, .98f, .76f).Hold(0, .96f, .2f, 0, -.2f, .96f).L(-.3f, .98f, .6f)),
            (.84f, Soft, Hasty.At(0, -.04f, -.04f).Hips(-2, 6).Bend(-2, 10, 4).Look(18).R(.28f, 1.34f, .5f).Hold(0, 1, 0, 0, 0, 1).L(-.48f, 1.1f, .3f)), (1, Soft, Hasty.At(0, -.05f, 0).Bend(4, 8, 6).Look(8).R(.46f, .9f, .16f).Hold(0, 1, 0, 0, 0, 1).L(-.6f, 1.06f, .1f)));
        /// <summary>A swing from far behind with both hands, and the water flies into the flames.</summary>
        public static readonly Clip Douse = Loop(1.25f, H(.46f),
            (0, Soft, Hasty.At(0, -.04f, 0).Bend(4, 8, 5).Look(2).R(.46f, .86f, .12f).Hold(0, 1, 0, 0, 0, 1).L(-.4f, 1, .2f)), (.24f, Soft, Hasty.At(.04f, -.1f, -.08f).Hips(2, 26).Bend(6, 38, 4).Look(0, -8).R(.52f, .98f, -.26f).Hold(-.1f, .92f, -.34f, 0, .34f, .92f).Both(-.05f, -.5f, .04f)),
            (.32f, Soft, Hasty.At(.05f, -.11f, -.1f).Hips(2, 30).Bend(6, 44, 4).Look(-2, -10).R(.54f, 1, -.32f).Hold(-.1f, .9f, -.4f, 0, .4f, .9f).Both(-.05f, -.5f, .04f)), (.46f, In, Hasty.At(0, -.08f, .14f).Hips(2, -8).Bend(6, -16).Look(-10).R(.16f, 1.42f, .72f).Hold(0, .42f, .9f, 0, -.9f, .42f).Both(0, -.5f, .04f)),
            (.6f, Out, Hasty.At(0, -.06f, .16f).Hips(0, -14).Bend(4, -26).Look(-12).R(.08f, 1.62f, .74f).Hold(0, -.1f, 1, 0, -1, -.1f).Both(0, -.5f, .04f)), (.84f, Soft, Hasty.At(0, -.05f, .02f).Bend(6, -4).Look(0).R(.36f, 1.06f, .34f).Hold(0, .9f, .4f, 0, -.4f, .9f).L(-.36f, 1, .26f)), (1, Soft, Hasty.At(0, -.03f, 0).Bend(4, 4).Look(4).R(.44f, .9f, .14f).Hold(0, 1, 0, 0, 0, 1).L(-.4f, .9f, .1f)));

        // ---------- faith ----------
        static readonly Pose Knees = S.Feet(-.15f, -.42f, .15f, -.42f, 70, 70).At(0, -.46f, .02f).Elbows(.8f, -.6f, -.3f);
        public static readonly Clip Pray = Loop(9, H(),
            (0, Soft, Knees.Bend(6, 0).Look(18).R(.16f, .87f, .33f).L(-.16f, .87f, .33f)), (.4f, Soft, Knees.Bend(9, 0).Look(24).R(.16f, .89f, .33f).L(-.16f, .89f, .33f)), (.52f, Soft, Knees.At(0, -.5f, -.12f).Hips(26, 0).Bend(44, 0).Look(72).R(.3f, -.08f, .74f).L(-.3f, -.08f, .74f)),
            (.68f, Soft, Knees.At(0, -.5f, -.12f).Hips(27, 0).Bend(46, 0).Look(74).R(.3f, -.1f, .74f).L(-.3f, -.1f, .74f)), (.82f, Soft, Knees.Bend(-6, 0).Look(-22).R(.42f, 1.28f, .38f).L(-.42f, 1.28f, .38f)), (.92f, Soft, Knees.Bend(-4, 0).Look(-14).R(.36f, 1.22f, .4f).L(-.36f, 1.22f, .4f)), (1, Soft, Knees.Bend(6, 0).Look(18).R(.16f, .87f, .33f).L(-.16f, .87f, .33f)));
        static readonly Pose Priest = S.Feet(-.16f, .16f, .2f, -.1f);
        /// <summary>The staff stands firm while the left hand gives its blessing.</summary>
        public static readonly Clip Bless = Loop(2.8f, H(.5f),
            (0, Soft, Priest.At(0, -.03f, 0).Bend(4, 10).Look(8).R(.42f, 1.1f, .28f).Hold(0, 1, .04f, 0, 0, 1).L(-.2f, 1.3f, .48f)), (.5f, Soft, Priest.At(0, -.04f, .04f).Bend(9, 16).Look(10).R(.42f, 1.16f, .3f).Hold(0, 1, .1f, 0, 0, 1).L(-.1f, 1.52f, .58f)), (1, Soft, Priest.At(0, -.03f, 0).Bend(4, 10).Look(8).R(.42f, 1.1f, .28f).Hold(0, 1, .04f, 0, 0, 1).L(-.2f, 1.3f, .48f))),
            Preach = Loop(3.2f, H(.2f, .7f),
            (0, Soft, Priest.At(0, -.03f, 0).Bend(2, 4).Look(-2).R(.44f, 1.3f, .3f).Hold(.05f, 1, .06f, 0, 0, 1).L(-.4f, 1.25f, .4f)), (.2f, Soft, Priest.At(0, .0f, .03f).Bend(-7, 0).Look(-12).R(.5f, 1.72f, .24f).Hold(.12f, 1, .02f, 0, 0, 1).L(-.5f, 1.86f, .26f)), (.42f, Soft, Priest.At(0, 0, .03f).Bend(-7, -8).Look(-10, 8).R(.48f, 1.68f, .26f).Hold(.1f, 1, .04f, 0, 0, 1).L(-.55f, 1.8f, .22f)),
            (.6f, Soft, Priest.At(0, -.05f, .05f).Bend(10, 12).Look(2).R(.42f, 1.2f, .3f).Hold(0, 1, .1f, 0, 0, 1).L(-.12f, 1.46f, .6f)), (.75f, Soft, Priest.At(0, -.05f, .05f).Bend(11, 8).Look(2, -8).R(.42f, 1.18f, .3f).Hold(0, 1, .1f, 0, 0, 1).L(-.3f, 1.44f, .56f)), (1, Soft, Priest.At(0, -.03f, 0).Bend(2, 4).Look(-2).R(.44f, 1.3f, .3f).Hold(.05f, 1, .06f, 0, 0, 1).L(-.4f, 1.25f, .4f)));

        // ---------- fighting: the blow lands after a quarter of a second, the way back fills the time until the next one ----------
        static Clip Fight(params (float, Ease, Pose)[] keys) => new(1.5f, H(.25f), keys);
        static readonly Pose Fence = S.Feet(-.19f, .3f, .22f, -.28f, 0, 12).Look(6).Guard(2, -8), Lunge = S.Feet(-.17f, .56f, .24f, -.4f, 0, 34).Look(8).Guard(4, -18);
        static readonly Pose SpearReady = Fence.At(0, -.1f, -.03f).Hips(2, 18).Bend(5, 16).R(.4f, 1.06f, -.14f).Hold(-.16f, .1f, .98f, 0, -1, .1f).L(-.15f, 1.16f, .34f).Elbows(.5f, .1f, -.8f);
        /// <summary>Shield up, a lunge, and the spear goes in from the hip.</summary>
        public static readonly Clip SpearLow = Fight((0, Soft, SpearReady), (.13f, Soft, Fence.At(0, -.11f, -.1f).Hips(2, 24).Bend(3, 28).R(.44f, 1.08f, -.36f).Hold(-.14f, .08f, .98f, 0, -1, .1f).L(-.12f, 1.18f, .36f).Elbows(.5f, .1f, -.8f)),
            (.25f, In, Lunge.At(0, -.2f, .2f).Hips(7, -8).Bend(13, -26).R(.2f, 1.18f, .62f).Hold(-.03f, .08f, 1, 0, -1, .1f).L(-.34f, 1.12f, .24f).Elbows(.5f, .1f, -.8f)), (.36f, Out, Lunge.At(0, -.2f, .21f).Hips(7, -9).Bend(13, -28).R(.19f, 1.18f, .64f).Hold(-.03f, .07f, 1, 0, -1, .1f).L(-.35f, 1.12f, .23f).Elbows(.5f, .1f, -.8f)), (.7f, Soft, SpearReady), (1.5f, Soft, SpearReady.At(0, -.12f, -.02f)));
        static readonly Pose Raised = Fence.At(0, -.09f, -.03f).Hips(2, 14).Bend(2, 20).R(.46f, 1.8f, -.12f).Hold(-.12f, -.1f, .99f, 0, -.99f, -.1f).L(-.13f, 1.22f, .36f).Elbows(1, -.3f, -.2f);
        /// <summary>The spear comes down over the rim of the shield.</summary>
        public static readonly Clip SpearHigh = Fight((0, Soft, Raised), (.13f, Soft, Fence.At(0, -.07f, -.08f).Hips(0, 20).Bend(-5, 32).R(.5f, 1.86f, -.34f).Hold(-.1f, -.04f, .99f, 0, -.99f, -.1f).L(-.1f, 1.24f, .38f).Elbows(1, -.3f, -.2f)),
            (.25f, In, Lunge.At(0, -.17f, .17f).Hips(6, -6).Bend(17, -24).R(.22f, 1.68f, .5f).Hold(-.04f, -.28f, .96f, 0, -.96f, -.28f).L(-.32f, 1.14f, .26f).Elbows(1, -.1f, -.3f)), (.36f, Out, Lunge.At(0, -.18f, .18f).Hips(6, -7).Bend(18, -26).R(.21f, 1.64f, .52f).Hold(-.04f, -.32f, .95f, 0, -.95f, -.3f).L(-.33f, 1.13f, .25f).Elbows(1, -.1f, -.3f)), (.72f, Soft, Raised), (1.5f, Soft, Raised.At(0, -.11f, -.02f)));

        static readonly Pose Broad = S.Feet(-.28f, .24f, .3f, -.24f, 0, 10).Look(6);
        static readonly Pose CoilR = Broad.At(.06f, -.09f, -.06f).Hips(2, 24).Bend(0, 36, 3).R(.46f, 1.34f, -.1f).Hold(.42f, .66f, -.62f, -.1f, .7f, .7f).Both(0, -.24f, 0), CoilL = Broad.At(-.06f, -.09f, -.04f).Hips(2, -22).Bend(2, -38, -3).R(-.24f, 1.26f, .26f).Hold(-.72f, .52f, -.46f, .3f, .6f, .7f).Both(0, -.24f, 0);
        /// <summary>Wide sweeps from side to side, and every now and then one straight down.</summary>
        public static readonly Clip SweepR = Fight((0, Soft, CoilR), (.1f, Soft, CoilR.At(.08f, -.08f, -.08f).Bend(-3, 44, 4)), (.25f, In, Broad.At(0, -.16f, .1f).Hips(5, -4).Bend(13, -8).R(.12f, 1.16f, .5f).Hold(.1f, -.06f, 1, -1, 0, .1f).Both(0, -.24f, 0)), (.38f, Out, Broad.At(-.05f, -.15f, .1f).Hips(4, -20).Bend(12, -36, -2).R(-.26f, 1.16f, .4f).Hold(-.94f, .04f, .3f, -.3f, 0, -.95f).Both(0, -.24f, 0)), (.8f, Soft, CoilL), (1.5f, Soft, CoilL.At(-.06f, -.11f, -.05f))),
            SweepL = Fight((0, Soft, CoilL), (.1f, Soft, CoilL.At(-.08f, -.08f, -.06f).Bend(0, -46, -4)), (.25f, In, Broad.At(0, -.15f, .1f).Hips(5, 2).Bend(12, 4).R(.12f, 1.2f, .5f).Hold(-.06f, 0, 1, 1, 0, .1f).Both(0, -.24f, 0)), (.38f, Out, Broad.At(.05f, -.14f, .08f).Hips(4, 18).Bend(8, 34, 2).R(.42f, 1.22f, .32f).Hold(.92f, .12f, .36f, .36f, 0, -.93f).Both(0, -.24f, 0)), (.8f, Soft, CoilR), (1.5f, Soft, CoilR.At(.06f, -.11f, -.07f))),
            Cleave = Fight((0, Soft, CoilR), (.13f, Soft, Broad.At(0, .01f, -.1f).Hips(-6, 6).Bend(-14, 8).Look(0).R(.1f, 1.94f, -.02f).Hold(.05f, .34f, -.94f, 0, .94f, .34f).Both(0, -.24f, 0)), (.25f, In, Broad.At(0, -.24f, .14f).Hips(14, 0).Bend(32, -4).Look(20).R(.06f, .98f, .5f).Hold(0, -.2f, .98f, 0, -.98f, -.2f).Both(0, -.24f, 0)), (.42f, Out, Broad.At(0, -.25f, .14f).Hips(14, 0).Bend(33, -4).Look(22).R(.06f, .92f, .48f).Hold(0, -.26f, .96f, 0, -.96f, -.26f).Both(0, -.24f, 0)), (.9f, Soft, CoilR), (1.5f, Soft, CoilR.At(.06f, -.11f, -.07f)));

        static readonly Pose Side = S.Feet(-.05f, .32f, .1f, -.3f, 0, 4).Hips(0, 38).Elbows(.8f, .35f, -.6f);
        static readonly Pose Full = Side.At(0, -.05f, -.02f).Bend(-2, 34).Look(-2, 4).L(-.06f, 1.52f, .68f).HoldL(0, 1, 0, 0, 0, 1).R(.13f, 1.56f, .02f).Pull(1);
        /// <summary>Holds the bow drawn, lets go, takes the next arrow from the quiver and draws again.</summary>
        public static readonly Clip Bow = new(1.5f, H(.3f), (0, Soft, Full), (.29f, Even, Full.R(.14f, 1.56f, -.01f)), (.34f, Out, Side.At(0, -.05f, -.03f).Bend(-3, 40).Look(-2, 4).L(-.06f, 1.5f, .7f).HoldL(0, .97f, .2f, 0, -.2f, .97f).R(.34f, 1.56f, -.16f)),
            (.62f, Soft, Side.At(0, -.04f, -.01f).Bend(3, 26).Look(4, 2).L(-.14f, 1.22f, .56f).HoldL(-.3f, .92f, .2f, 0, -.2f, 1).R(.26f, 1.76f, -.2f)), (.72f, Soft, Side.At(0, -.04f, -.01f).Bend(3, 24).Look(6, 2).L(-.14f, 1.2f, .56f).HoldL(-.3f, .92f, .2f, 0, -.2f, 1).R(.22f, 1.84f, -.16f)), (.98f, Soft, Side.At(0, -.05f, 0).Bend(6, 14).Look(20, 0).L(-.12f, 1.26f, .54f).HoldL(-.25f, .95f, .1f, 0, -.1f, 1).R(-.02f, 1.3f, .3f).Pull(.02f)),
            (1.12f, Soft, Side.At(0, -.05f, 0).Bend(3, 20).Look(4, 2).L(-.08f, 1.42f, .62f).HoldL(-.1f, 1, .05f, 0, 0, 1).R(0, 1.44f, .28f).Pull(.15f)), (1.4f, Soft, Full), (1.5f, Even, Full));
        static readonly Pose Aimed = S.Feet(-.16f, .28f, .2f, -.24f).At(0, -.06f, 0).Hips(0, 22).Bend(4, 8).Look(4, 0, 8).R(.17f, 1.4f, .2f).Hold(0, 1, 0, 0, 0, 1).Both(0, -.04f, .36f).Elbows(.8f, -.5f, -.3f).Pull(1);
        /// <summary>Aims, shoots, puts the bow on the ground and spans it with both hands.</summary>
        public static readonly Clip Crossbow = new(1.5f, H(.3f), (0, Soft, Aimed), (.3f, Even, Aimed), (.34f, Out, Aimed.At(0, -.05f, -.05f).Bend(-3, 12).R(.19f, 1.42f, .1f).Hold(0, .96f, -.2f, 0, .2f, .96f).Pull(0)), (.5f, Soft, Aimed.At(0, -.06f, -.01f).Pull(0)),
            (.72f, Soft, S.Feet(-.16f, .12f, .14f, .34f).At(0, -.2f, -.02f).Hips(16, 0).Bend(34, 0).Look(50).R(.09f, .74f, .42f).Hold(0, .2f, .98f, 0, -.98f, .2f).L(-.09f, .62f, .44f)), (.8f, Soft, S.Feet(-.16f, .12f, .14f, .34f).At(0, -.24f, -.02f).Hips(18, 0).Bend(38, 0).Look(54).R(.09f, .7f, .42f).Hold(0, .2f, .98f, 0, -.98f, .2f).L(-.07f, .5f, .46f)), (1.02f, Soft, S.Feet(-.16f, .12f, .14f, .34f).At(0, -.12f, -.04f).Hips(8, 0).Bend(20, 0).Look(44).R(.09f, .84f, .4f).Hold(0, .2f, .98f, 0, -.98f, .2f).L(-.07f, .92f, .4f).Pull(1)),
            (1.4f, Soft, Aimed), (1.5f, Even, Aimed));
        static readonly Pose Aback = S.Feet(-.14f, .34f, .2f, -.3f, 0, 4).At(0, -.08f, -.08f).Hips(-3, 26).Bend(-8, 30).Look(-2).R(.5f, 1.74f, -.3f).Hold(-.1f, .16f, .98f, 0, -1, .16f).L(-.2f, 1.5f, .54f).Elbows(1, -.2f, -.3f);
        public static readonly Clip Throw = new(1.5f, H(.3f), (0, Soft, Aback), (.16f, Soft, Aback.Bend(-12, 36)), (.3f, In, Lunge.At(0, -.12f, .16f).Hips(8, -10).Bend(20, -30).R(.2f, 1.66f, .6f).Hold(0, -.1f, .99f, 0, -.99f, -.1f).L(-.42f, 1, -.1f)), (.45f, Out, Lunge.At(0, -.14f, .18f).Hips(8, -14).Bend(24, -38).R(.06f, 1.2f, .56f).Hold(0, -.3f, .95f, 0, -.95f, -.3f).L(-.42f, .95f, -.16f)), (.9f, Soft, Fence.At(0, -.07f, 0).Bend(4, 10).R(.4f, 1.2f, .06f).Hold(0, .4f, .9f, 0, -.9f, .4f)), (1.4f, Soft, Aback), (1.5f, Even, Aback));

        // in the saddle: the legs lie along the horse
        static readonly Pose Couch = S.At(0, 0, 0).Bend(8, 12).Look(4).R(.4f, 1.1f, .02f).Hold(-.1f, -.07f, .99f, 0, -.99f, -.07f).L(-.18f, 1.08f, .4f).Guard(0, -14).Elbows(.8f, .1f, -.6f), Over_ = S.Bend(0, 16).Look(10).R(.48f, 1.78f, -.12f).Hold(-.12f, -.24f, .96f, 0, -.96f, -.24f).L(-.18f, 1.08f, .4f).Guard(0, -14).Elbows(1, -.3f, -.2f);
        public static readonly Clip LanceHit = Fight((0, Soft, Couch), (.12f, Soft, Couch.At(0, 0, -.05f).Bend(2, 24).R(.44f, 1.12f, -.24f)), (.25f, In, Couch.At(0, .02f, .08f).Bend(19, -22).R(.22f, 1.16f, .56f).Hold(-.03f, -.16f, .98f, 0, -.98f, -.16f)), (.36f, Out, Couch.At(0, .02f, .08f).Bend(20, -24).R(.21f, 1.15f, .57f).Hold(-.03f, -.18f, .98f, 0, -.98f, -.18f)), (.8f, Soft, Couch), (1.5f, Soft, Couch.Bend(9, 14))),
            Stab = Fight((0, Soft, Over_), (.12f, Soft, Over_.Bend(-7, 28).R(.52f, 1.88f, -.3f)), (.25f, In, Over_.At(0, .02f, .05f).Bend(20, -22).R(.28f, 1.5f, .52f).Hold(0, -.52f, .85f, 0, -.85f, -.52f)), (.38f, Out, Over_.At(0, .02f, .05f).Bend(22, -24).R(.27f, 1.42f, .52f).Hold(0, -.56f, .82f, 0, -.82f, -.56f)), (.8f, Soft, Over_), (1.5f, Soft, Over_.Bend(1, 18)));

        // ---------- the end ----------
        static Clip Down(params (float, Ease, Pose)[] keys) => new(1.2f, H(), keys);
        public static readonly Clip[] Falls =
        {
            Down((0, Soft, S), (.16f, Out, S.At(0, -.08f, -.1f).Hips(-10, 6).Bend(-22, 14).Look(-26).R(.6f, 1.5f, .1f).L(-.55f, 1.6f, .15f).Hold(.5f, .7f, .3f, 0, 0, 1).Guard(-20, -50).Feet(-.2f, .16f, .2f, -.16f)), (.5f, Soft, S.At(0, -.34f, -.34f).Hips(-44, 8).Bend(-10, 6).Look(-40).R(.72f, 1.02f, -.3f).L(-.66f, 1.1f, -.2f).Hold(.8f, .5f, .1f, 0, 0, 1).Guard(-50, -40).Feet(-.2f, .24f, .22f, .14f, -20, 10)),
                (.8f, In, S.At(.02f, -.7f, -.6f).Hips(-88, 6).Bend(0, 4).Look(-84, 24).R(.78f, .1f, -.96f).L(-.7f, .1f, -1.3f).Hold(.95f, .03f, .3f, 0, 1, 0).Guard(-86, -30).Feet(-.26f, .06f, .3f, -.02f, -50, -46)), (.92f, Out, S.At(.02f, -.67f, -.6f).Hips(-85, 6).Bend(3, 4).Look(-80, 24).R(.78f, .14f, -.96f).L(-.7f, .13f, -1.3f).Hold(.95f, .05f, .3f, 0, 1, 0).Guard(-86, -30).Feet(-.26f, .08f, .3f, .02f, -50, -46)), (1.2f, Soft, S.At(.02f, -.71f, -.6f).Hips(-88, 6).Bend(0, 4).Look(-84, 34).R(.78f, .08f, -.96f).L(-.7f, .08f, -1.3f).Hold(.95f, .02f, .3f, 0, 1, 0).Guard(-88, -30).Feet(-.28f, .06f, .32f, -.02f, -52, -60))),
            Down((0, Soft, S), (.22f, Soft, S.At(0, -.22f, .02f).Hips(10, -4).Bend(30, -8).Look(44).R(.14f, 1, .24f).L(-.12f, .98f, .24f).Hold(.6f, .6f, .5f, 0, 0, 1).Feet(-.18f, .14f, .2f, -.2f, 0, 30)), (.55f, In, S.At(0, -.43f, .06f).Hips(12, -6).Bend(34, -8).Look(54).R(.16f, .74f, .28f).L(-.12f, .72f, .28f).Hold(.8f, .3f, .5f, 0, 0, 1).Feet(-.18f, -.36f, .2f, -.42f, 70, 70)),
                (.7f, Soft, S.At(0, -.44f, .1f).Hips(16, -8).Bend(32, -8).Look(56).R(.2f, .66f, .34f).L(-.16f, .66f, .34f).Hold(.85f, .2f, .5f, 0, 0, 1).Feet(-.18f, -.36f, .2f, -.42f, 70, 70)), (.98f, In, S.At(.03f, -.7f, .34f).Hips(84, -8).Bend(3, -4).Look(86, 50).R(.52f, .1f, 1.2f).L(-.46f, .1f, .94f).Hold(.9f, .04f, .4f, 0, 1, 0).Guard(88, 0).Feet(-.24f, -.36f, .26f, -.42f, 84, 84)), (1.2f, Soft, S.At(.03f, -.71f, .36f).Hips(87, -8).Bend(1, -4).Look(88, 56).R(.54f, .08f, 1.22f).L(-.48f, .08f, .96f).Hold(.9f, .02f, .4f, 0, 1, 0).Guard(88, 0).Feet(-.24f, -.36f, .26f, -.42f, 86, 86))),
            Down((0, Soft, S), (.2f, Out, S.At(-.08f, -.1f, 0).Hips(-4, 20, 10).Bend(-6, 26, 12).Look(-8, 40).R(.4f, 1.5f, .3f).L(-.6f, 1.05f, .1f).Hold(.4f, .8f, .4f, 0, 0, 1)), (.62f, Soft, S.At(-.34f, -.42f, 0).Hips(-4, 26, 48).Bend(4, 16, 12).Look(-4, 40, 40).R(.1f, 1.2f, .4f).L(-1, .5f, .2f).Hold(.2f, .7f, .7f, 0, 0, 1).Feet(-.2f, .1f, .16f, -.12f)),
                (.88f, In, S.At(-.62f, -.68f, .02f).Hips(-4, 24, 86).Bend(6, 8, 4).Look(0, 30, 84).R(-.96f, .12f, .62f).L(-1.3f, .1f, .34f).Hold(-.3f, .03f, .95f, 0, 1, 0).Guard(80, -60).Feet(-.1f, .1f, .14f, -.26f, 20, 30)), (1.2f, Soft, S.At(-.62f, -.7f, .02f).Hips(-6, 20, 90).Bend(4, 4, 2).Look(-4, 24, 90).R(-1, .08f, .62f).L(-1.34f, .08f, .34f).Hold(-.3f, .01f, .95f, 0, 1, 0).Guard(86, -60).Feet(-.08f, .12f, .14f, -.3f, 20, 30)))
        };
    }
}
