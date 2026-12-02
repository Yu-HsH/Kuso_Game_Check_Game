using System;
using UnityEngine;

namespace MangGameQA.Platformer
{
    // The view renders the same layout and positions used by M1Run.
    internal sealed class M1StageView : IDisposable
    {
        [Serializable]
        internal sealed class EffectsArt
        {
            public Sprite deathStar;
            public Texture2D puffAtlas;
            public Sprite speedLines;
        }

        private const float CameraHeight = 4.65f;
        private const int TrailSampleCount = 17;
        private const float ImpactSeconds = 0.23f;
        private const float PuffSeconds = 0.30f;
        private static readonly string[] PlayerFrames =
        {
            "mushroom_idle_32", "mushroom_run_a_32", "mushroom_run_b_32", "mushroom_jump_32",
            "mushroom_fall_32", "mushroom_hurt_32", "mushroom_speed_32"
        };

        private readonly Camera camera;
        private readonly SpriteRenderer background;
        private readonly SpriteRenderer player;
        private readonly SpriteRenderer impact;
        private readonly SpriteRenderer respawnPuff;
        private readonly SpriteRenderer footDust;
        private readonly SpriteRenderer speedLines;
        private readonly Sprite[] puffFrames;
        private readonly SpriteRenderer[] enemies = new SpriteRenderer[2];
        private readonly SpriteRenderer[] coins = new SpriteRenderer[M1Course.Coins.Length];
        private readonly SpriteRenderer[] ghosts = new SpriteRenderer[5];
        private readonly Sprite[] playerSprites = Array.ConvertAll(PlayerFrames, Load);
        private readonly Sprite[][] enemySprites =
        {
            EnemyFrames("red"), EnemyFrames("green")
        };
        private readonly Pose[] history = new Pose[TrailSampleCount];

        private int trailCursor;
        private int recordedPoses;
        private bool facingLeft;
        private bool snapCamera = true;
        private float cameraVelocity;

        public M1StageView(Transform root, M1Run run, EffectsArt art)
        {
            Transform terrain = Layer(root, "Terrain");
            Transform actors = Layer(root, "Actors");
            Transform scenery = Layer(root, "Scenery");
            Transform effects = Layer(root, "Afterimages");

            camera = Layer(root, "M1 Camera").gameObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraHeight;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.67f, 0.82f, 0.83f);
            background = Make(scenery, "Sky and hills", Load("BG_sky_hills_640x360"), -10);
            Sprite grass = Load("TILE_grass_top_16");
            Sprite dirt = Load("TILE_dirt_16");
            Sprite ledge = Load("TILE_platform_16");
            const float capHeight = 0.5f;
            foreach (var solid in M1Course.Solids)
            {
                float width = solid.Right - solid.Left;
                float x = (solid.Left + solid.Right) / 2f;
                bool raised = solid.Top > 0f;
                Tile(terrain, raised ? "Step" : "Grass", raised ? ledge : grass,
                    x, solid.Top - capHeight / 2f, width, capHeight, 1);
                // The ledge cap has transparent padding; fill behind it up to the solid top.
                float bodyHeight = solid.Top - solid.Bottom - (raised ? 0f : capHeight);
                if (bodyHeight > 0f)
                    Tile(terrain, "Dirt", dirt, x, solid.Bottom + bodyHeight / 2f, width, bodyHeight, 0);
            }

            var gate = Make(scenery, "Castle gate", Load("OBJ_goal_arch_48x64"), 2);
            Present(gate, M1Course.GateStart + 2.2f, 2.45f, 4.3f, 4.9f);
            for (int i = 0; i < coins.Length; i++)
            {
                var point = M1Course.Coins[i];
                coins[i] = Make(actors, "Spore coin", Load("OBJ_spore_coin_16"), 3);
                Present(coins[i], point.X, point.Y, 0.52f, 0.52f);
            }

            for (int i = 0; i < enemies.Length; i++)
                enemies[i] = Make(actors, i == 0 ? "Red hat" : "Green hat", enemySprites[i][0], 5);

            player = Make(actors, "Mushroom", playerSprites[0], 7);
            Transform playEffects = Layer(root, "M1 Gameplay FX");
            puffFrames = SlicePuff(art.puffAtlas);
            impact = Make(playEffects, "M1 Death Star", art.deathStar, 8);
            respawnPuff = Make(playEffects, "M1 Respawn Puff", puffFrames[0], 6);
            footDust = Make(playEffects, "M1 Foot Dust", puffFrames[0], 6);
            speedLines = Make(playEffects, "M1 Speed Lines", art.speedLines, 5);
            ShowEffects(run, float.PositiveInfinity, float.PositiveInfinity);
            for (int i = 0; i < ghosts.Length; i++)
            {
                ghosts[i] = Make(effects, "Afterimage", playerSprites[0], 4);
                ghosts[i].color = new Color(0.73f, 0.91f, 1f, 0.38f - 0.052f * i);
            }

            UpdateActors(run, 0, true);
            Follow(run, 0f);
        }

        public void UpdateActors(M1Run run, int direction, bool reset)
        {
            if (reset)
            {
                facingLeft = false;
                snapCamera = true;
                recordedPoses = 0;
                trailCursor = 0;
            }

            if (direction != 0)
                facingLeft = direction < 0;

            bool moving = Mathf.Abs(run.HorizontalSpeed) > 0.01f;
            player.sprite = playerSprites[Frame(run, moving)];
            player.flipX = facingLeft;
            Present(player, run.X, run.Y + 0.52f, 1.17f, 1.17f);
            for (int i = 0; i < enemies.Length; i++)
            {
                float x = run.EnemyX(i);
                float before = enemies[i].transform.localPosition.x;
                bool walking = !reset && Mathf.Abs(x - before) > 0.0001f;
                if (walking)
                    enemies[i].flipX = x < before;
                enemies[i].sprite = enemySprites[i][walking ? 1 + (run.ElapsedTicks / 7) % 2 : 0];
                Present(enemies[i], x, 0.43f, 1.02f, 1.02f);
            }

            for (int i = 0; i < coins.Length; i++)
                coins[i].enabled = !run.HasCoin(i);

            UpdateGhosts(moving ? run.GhostCount : 0,
                new Pose(player.transform.localPosition, player.sprite, player.flipX));
        }

        public void Follow(M1Run run, float delta)
        {
            float halfWidth = CameraHeight * camera.aspect;
            float lead = (facingLeft ? -1f : 1f) * (1.6f + 0.09f * Mathf.Abs(run.HorizontalSpeed));
            float rawTarget = run.X + lead;
            float targetX = halfWidth < M1Course.Length / 2f
                ? Mathf.Clamp(rawTarget, halfWidth, M1Course.Length - halfWidth)
                : M1Course.Length / 2f;
            float x = snapCamera
                ? targetX
                : Mathf.SmoothDamp(camera.transform.localPosition.x, targetX, ref cameraVelocity, 0.12f, Mathf.Infinity, delta);
            if (snapCamera)
                cameraVelocity = 0f;
            snapCamera = false;
            camera.transform.localPosition = new Vector3(x, 2.25f, -10f);

            float height = Mathf.Max(2f * CameraHeight, 2f * halfWidth * 360f / 640f);
            Present(background, x, 2.25f, height * 640f / 360f, height);
        }

        public void ShowDeath(float progress)
        {
            Vector3 size = player.sprite.bounds.size;
            player.transform.localScale = new Vector3(
                1.17f * (1f + progress * 0.22f) / size.x,
                1.17f * (1f - progress * 0.63f) / size.y, 1f);
            player.color = new Color(1f, 0.88f, 0.82f, 1f - progress);
        }

        public void ShowReappearance(float progress)
        {
            Vector3 size = player.sprite.bounds.size;
            player.transform.localScale = new Vector3(1.17f / size.x,
                1.17f * Mathf.Lerp(0.82f, 1f, progress) / size.y, 1f);
            player.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.65f, 1f, progress));
        }

        public void ShowEffects(M1Run run, float deathAge, float respawnAge)
        {
            bool playing = run.Phase == RunPhase.Playing;
            impact.enabled = !playing && deathAge < ImpactSeconds;
            if (impact.enabled)
            {
                float progress = deathAge / ImpactSeconds;
                float size = Mathf.Lerp(0.65f, 1.45f, progress);
                impact.color = new Color(1f, 1f, 1f, 1f - progress);
                Present(impact, run.X, Mathf.Max(-1.55f, run.Y + 0.9f), size, size);
            }

            respawnPuff.enabled = playing && respawnAge < PuffSeconds;
            if (respawnPuff.enabled)
            {
                float progress = respawnAge / PuffSeconds;
                respawnPuff.sprite = puffFrames[Mathf.Min(puffFrames.Length - 1, (int)(progress * puffFrames.Length))];
                Present(respawnPuff, M1Course.StartX, 0.37f, 1.20f, 1.20f);
            }

            float speed = run.HorizontalSpeed;
            speedLines.enabled = playing && Mathf.Abs(speed) > M1Run.BaseSpeed + 0.1f;
            footDust.enabled = speedLines.enabled && run.Grounded;
            if (speedLines.enabled)
            {
                float side = Mathf.Sign(speed);
                speedLines.flipX = speed < 0f;
                speedLines.color = new Color(1f, 1f, 1f, 0.84f);
                Present(speedLines, run.X - side * 0.87f, run.Y + 0.36f, 1.42f, 0.355f);
                if (footDust.enabled)
                {
                    footDust.sprite = puffFrames[(run.ElapsedTicks / 3) % puffFrames.Length];
                    footDust.color = new Color(1f, 1f, 1f, 0.65f);
                    Present(footDust, run.X - side * 0.53f, run.Y + 0.24f, 0.71f, 0.71f);
                }
            }
        }

        public void Dispose()
        {
            foreach (var frame in puffFrames)
                UnityEngine.Object.Destroy(frame);
        }

        private static Sprite[] SlicePuff(Texture2D atlas)
        {
            const int columns = 3;
            const int rows = 2;
            int width = atlas.width / columns;
            int height = atlas.height / rows;
            var frames = new Sprite[columns * rows];
            for (int i = 0; i < frames.Length; i++)
            {
                var area = new Rect(i % columns * width, (rows - 1 - i / columns) * height, width, height);
                frames[i] = Sprite.Create(atlas, area, new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
            }
            return frames;
        }

        private static int Frame(M1Run run, bool moving)
        {
            if (run.Phase == RunPhase.Respawning || run.Phase == RunPhase.GameOver)
                return 5;
            if (!run.Grounded)
                return run.VerticalSpeed > 0f ? 3 : 4;
            if (!moving)
                return 0;
            return run.SpeedMultiplier > 1 ? 6 : 1 + (run.ElapsedTicks / 6) % 2;
        }

        private void UpdateGhosts(int count, Pose pose)
        {
            if (count == 0)
                recordedPoses = 0;

            for (int i = 0; i < ghosts.Length; i++)
            {
                int stepsBack = (i + 1) * 3;
                bool visible = i < count && recordedPoses >= stepsBack;
                ghosts[i].enabled = visible;
                if (!visible)
                    continue;

                Pose old = history[(trailCursor + TrailSampleCount - stepsBack) % TrailSampleCount];
                ghosts[i].sprite = old.Sprite;
                ghosts[i].flipX = old.Flipped;
                Present(ghosts[i], old.Position.x, old.Position.y, 1.17f, 1.17f);
            }

            if (count > 0)
            {
                history[trailCursor] = pose;
                trailCursor = (trailCursor + 1) % TrailSampleCount;
                recordedPoses = Mathf.Min(TrailSampleCount, recordedPoses + 1);
            }
        }

        private static Sprite[] EnemyFrames(string hat)
        {
            return new[] { Load($"enemy_{hat}_idle_32"), Load($"enemy_{hat}_walk_a_32"), Load($"enemy_{hat}_walk_b_32") };
        }

        private static Sprite Load(string name)
        {
            var sprite = Resources.Load<Sprite>("M1Art/" + name);
            return sprite != null ? sprite : throw new InvalidOperationException("Missing M1 sprite: " + name);
        }

        private static Transform Layer(Transform parent, string name)
        {
            var layer = new GameObject(name).transform;
            layer.SetParent(parent, false);
            return layer;
        }

        private static SpriteRenderer Make(Transform parent, string name, Sprite sprite, int order)
        {
            var item = Layer(parent, name).gameObject.AddComponent<SpriteRenderer>();
            item.sprite = sprite;
            item.sortingOrder = order;
            return item;
        }

        private static void Present(SpriteRenderer item, float x, float y, float width, float height)
        {
            Vector3 size = item.sprite.bounds.size;
            item.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
            item.transform.localPosition = new Vector3(x, y, 0f);
        }

        private static void Tile(Transform parent, string name, Sprite sprite, float x, float y,
            float width, float height, int order)
        {
            SpriteRenderer item = Make(parent, name, sprite, order);
            item.drawMode = SpriteDrawMode.Tiled;
            item.size = new Vector2(width, height);
            item.transform.localPosition = new Vector3(x, y, 0f);
        }

        private readonly struct Pose
        {
            public Pose(Vector3 position, Sprite sprite, bool flipped)
                => (Position, Sprite, Flipped) = (position, sprite, flipped);

            public Vector3 Position { get; }
            public Sprite Sprite { get; }
            public bool Flipped { get; }
        }
    }
}
