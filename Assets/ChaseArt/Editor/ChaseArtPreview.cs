using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Escape.ChaseArt
{
    internal sealed class ChaseArtPreview : EditorWindow
    {
        const string Root = "Assets/ChaseArt/";
        const int Width = 800;
        const int Height = 360;
        const int Floor = 270;
        static readonly Rect SlideButton = new Rect(24, 286, 72, 56);
        static readonly Rect JumpButton = new Rect(704, 286, 72, 56);
        static readonly string[] OverlayNames = { "Stage", "Upgrade", "Captured", "Clear", "Ending" };
        static readonly string[] OverlayGlyphs = { "", "UpgradeGlyph", "CaptureGlyph", "ClearGlyph", "EndingGlyph" };
        static readonly string[] OverlayTitles = { "", "CHOOSE A BOOST", "CAUGHT", "STAGE CLEAR", "YOU ESCAPED" };
        static readonly string[] OverlayActions = { "", "SPEED", "RETRY", "CONTINUE", "RETURN" };

        [Serializable] public sealed class Manifest { public SpriteInfo[] sprites; public AudioInfo[] audio; }
        [Serializable] public sealed class SpriteInfo
        {
            public string name, category;
            public int width, height, frameCount, fps;
            public float pivotX, pivotY;
            public bool loop, hasTransparency;
            public string Path => Root + category + "/" + name + ".png";
        }
        [Serializable] public sealed class AudioInfo { public string name; public bool loop; }
        [Serializable] public sealed class Layout { public Stage[] stages; }
        [Serializable] public sealed class Stage { public string title; public Item[] items; }
        [Serializable] public sealed class Item { public string name; public int x, y, frame; public bool anchor, flip; }

        Dictionary<string, SpriteInfo> catalog;
        readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        Stage[] stages;
        int stage, overlay, slideMilestones;
        bool keySlide, mouseSlide, mouseJump, paused;
        string player = "PlayerRun", monster = "MonsterChase";
        double playerSince, monsterSince, time;
        GUIStyle small, headline;
        Rect board;
        float boardScale;

        [MenuItem("ESCAPE/Chase Art Preview")]
        static void Open() => GetWindow<ChaseArtPreview>("Chase Art");

        static T Read<T>(string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + name + ".json");
            return asset == null ? default : JsonUtility.FromJson<T>(asset.text);
        }

        void OnEnable()
        {
            minSize = new Vector2(640, 345);
            catalog = Read<Manifest>("ArtManifest")?.sprites.ToDictionary(info => info.name);
            stages = Read<Layout>("PreviewLayout")?.stages;
            time = playerSince = monsterSince = EditorApplication.timeSinceStartup;
        }

        void OnLostFocus()
        {
            keySlide = mouseSlide = mouseJump = false;
            GUIUtility.hotControl = 0;
        }

        float Duration(string name) => catalog.TryGetValue(name, out var info) ? (float)info.frameCount / Mathf.Max(1, info.fps) : .25f;

        void SetPlayer(string next)
        {
            player = next;
            playerSince = time;
            if (next == "PlayerSlideEnter") slideMilestones = 1;
            if (next == "PlayerSlideHold") slideMilestones |= 2;
            if (next == "PlayerSlideExit") slideMilestones |= 4;
        }

        void Update()
        {
            if (catalog == null || paused) return;
            time = EditorApplication.timeSinceStartup;
            var held = keySlide || mouseSlide;
            var elapsed = time - playerSince;
            if (player == "PlayerRun" && held) SetPlayer("PlayerSlideEnter");
            else if (player == "PlayerSlideEnter" && elapsed >= Duration(player)) SetPlayer(held ? "PlayerSlideHold" : "PlayerSlideExit");
            else if (player == "PlayerSlideHold" && !held) SetPlayer("PlayerSlideExit");
            else if (player == "PlayerSlideExit" && elapsed >= Duration(player)) SetPlayer(held ? "PlayerSlideEnter" : "PlayerRun");
            else if (player == "PlayerJumpRise" && elapsed >= Duration(player)) SetPlayer("PlayerJumpApex");
            else if (player == "PlayerJumpApex" && elapsed >= Duration(player)) SetPlayer("PlayerJumpFall");
            else if (player == "PlayerJumpFall" && elapsed >= Duration(player)) SetPlayer("PlayerLand");
            else if (player == "PlayerLand" && elapsed >= Duration(player)) SetPlayer("PlayerRun");
            if (monster == "MonsterAnticipate" && time - monsterSince >= Duration(monster)) SetMonster("MonsterCatch");
            Repaint();
        }

        void SetMonster(string next)
        {
            monster = next;
            monsterSince = time;
        }

        void TogglePause()
        {
            if (paused)
            {
                double gap = EditorApplication.timeSinceStartup - time;
                playerSince += gap;
                monsterSince += gap;
            }
            paused = !paused;
        }

        bool Airborne => player == "PlayerJumpRise" || player == "PlayerJumpApex" || player == "PlayerJumpFall";
        void Jump()
        {
            if (!paused && player == "PlayerRun") SetPlayer("PlayerJumpRise");
        }

        void HandleInput(Rect content, float scale)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID("ChaseArtButtons".GetHashCode(), FocusType.Passive);
            Vector2 p = (e.mousePosition - content.position) / scale;
            if ((e.type == EventType.KeyDown || e.type == EventType.KeyUp)
                && (e.keyCode == KeyCode.LeftShift || e.keyCode == KeyCode.S || e.keyCode == KeyCode.Space))
            {
                if (e.keyCode == KeyCode.Space)
                {
                    if (e.type == EventType.KeyDown) Jump();
                }
                else keySlide = e.type == EventType.KeyDown;
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && overlay == 0)
            {
                if (SlideButton.Contains(p)) mouseSlide = true;
                else if (JumpButton.Contains(p)) { mouseJump = true; Jump(); }
                else if (new Rect(738, 16, 36, 32).Contains(p)) { TogglePause(); e.Use(); }
                if (mouseSlide || mouseJump)
                {
                    GUIUtility.hotControl = id;
                    e.Use();
                }
            }
            else if ((e.rawType == EventType.MouseUp || e.type == EventType.Ignore) && GUIUtility.hotControl == id)
            {
                mouseSlide = mouseJump = false;
                GUIUtility.hotControl = 0;
                if (e.type == EventType.MouseUp) e.Use();
            }
        }

        int Frame(string name, double since)
        {
            if (!catalog.TryGetValue(name, out var s) || s.frameCount == 0) return 0;
            int frame = Mathf.Max(0, (int)((time - since) * s.fps));
            return s.loop ? frame % s.frameCount : Mathf.Min(s.frameCount - 1, frame);
        }

        Rect OnBoard(float x, float y, float width, float height) =>
            new Rect(board.x + x * boardScale, board.y + y * boardScale, width * boardScale, height * boardScale);

        void Draw(string name, float x, float y, int frame = 0, bool anchor = false, bool flip = false)
        {
            if (!catalog.TryGetValue(name, out var info)) return;
            if (!textures.TryGetValue(name, out var texture))
            {
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(info.Path);
                if (texture == null) return;
                textures[name] = texture;
            }
            if (anchor)
            {
                x -= Mathf.Round(info.width * info.pivotX);
                y -= Mathf.Round(info.height * (1 - info.pivotY));
            }

            float uvWidth = 1f / info.frameCount;
            float startU = (Mathf.Clamp(frame, 0, info.frameCount - 1) + (flip ? 1 : 0)) * uvWidth;
            GUI.DrawTextureWithTexCoords(OnBoard(x, y, info.width, info.height), texture,
                new Rect(startU, 0, flip ? -uvWidth : uvWidth, 1), true);
        }

        void Text(string value, float x, float y, float width, bool large = false)
        {
            if (small == null)
            {
                small = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 10 };
                small.normal.textColor = new Color32(220, 233, 250, 255);
                headline = new GUIStyle(small) { fontSize = 18 };
            }
            var style = large ? headline : small;
            style.fontSize = Mathf.Max(7, Mathf.RoundToInt((large ? 18 : 10) * boardScale));
            GUI.Label(OnBoard(x, y, width, large ? 23 : 14), value, style);
        }

        void DrawStage()
        {
            var selected = stages[stage];
            foreach (var item in selected.items) Draw(item.name, item.x, item.y, item.frame, item.anchor, item.flip);
            float lift = 0;
            var progress = Mathf.Clamp01((float)(time - playerSince) / Duration(player));
            if (Airborne)
                lift = player == "PlayerJumpRise" ? 54 * progress : player == "PlayerJumpFall" ? 54 * (1 - progress) : 54;

            Draw(monster, 85, Floor, Frame(monster, monsterSince), true);
            Draw(player, 203, Floor - Mathf.Round(lift), Frame(player, playerSince), true);
            Draw("StagePanel", 24, 16);
            Draw("CoinPanel", 122, 16);
            Draw("CoinIcon", 132, 25);
            Draw("PauseButton" + (paused ? "Pressed" : ""), 738, 16);
            Draw("PauseGlyph", 748, 24);
            Draw("EffectPanel", 599, 16);
            Draw(stage == 1 ? "SpringShoeIcon" : "SpeedShoeIcon", 609, 23);
            Draw("TimerTrack", 634, 34);
            Draw(stage == 1 ? "SpringTimerFill" : "SpeedTimerFill", 634, 34);
            Text($"STAGE {stage+1:00}", 24, 24, 88);
            Text("012", 145, 24, 37);
            Text(stage == 1 ? "SPRING   04" : "SPEED   04", 628, 20, 80);
            Text(selected.title.ToUpperInvariant(), 250, 18, 300, true);
            Text("ESCAPE / CHASE ART", 250, 39, 300);
            Draw((mouseSlide || keySlide) ? "SlideButtonPressed" : "SlideButton", 24, 286);
            Draw("SlideGlyph", 48, 292);
            Text("SLIDE", 24, 318, 72);
            Draw((mouseJump || Airborne) ? "JumpButtonPressed" : "JumpButton", 704, 286);
            Draw("JumpGlyph", 728, 292);
            Text("JUMP", 704, 318, 72);
            if (overlay != 0) DrawOverlay();
        }

        void DrawOverlay()
        {
            EditorGUI.DrawRect(OnBoard(0, 0, Width, Height), new Color(0, 0, 0, .62f));
            Draw("ModalPanel", 240, 97);
            Draw(OverlayGlyphs[overlay], 384, 109);
            Text(OverlayTitles[overlay], 240, 146, 320, true);
            if (overlay == 1)
            {
                Draw("ModalButtonSelected", 264, 183);
                Draw("ModalButton", 408, 183);
                Draw("SpeedShoeIcon", 320, 191);
                Draw("SpringShoeIcon", 464, 191);
                Text(OverlayActions[overlay], 264, 211, 128);
                Text("SPRING", 408, 211, 128);
            }
            else
            {
                Draw("ModalButtonSelected", 336, 183);
                Text(OverlayActions[overlay], 336, 203, 128);
            }
        }

        void OnGUI()
        {
            if (catalog == null || stages == null)
            {
                EditorGUILayout.HelpBox("Art catalog or stage layouts could not be loaded. Reopen this preview after import.", MessageType.Error);
                return;
            }
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                stage = EditorGUILayout.Popup(stage, stages.Select(s => s.title).ToArray(), EditorStyles.toolbarPopup, GUILayout.Width(100));
                overlay = EditorGUILayout.Popup(overlay, OverlayNames, EditorStyles.toolbarPopup, GUILayout.Width(90));
                if (GUILayout.Button("Chase", EditorStyles.toolbarButton)) SetMonster("MonsterChase");
                if (GUILayout.Button("Catch sequence", EditorStyles.toolbarButton)) SetMonster("MonsterAnticipate");
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(paused ? "Resume" : "Pause", EditorStyles.toolbarButton)) TogglePause();
            }
            boardScale = Mathf.Min(position.width / Width, (position.height - 72) / Height);
            board = new Rect((position.width - Width * boardScale) / 2, 26, Width * boardScale, Height * boardScale);
            HandleInput(board, boardScale);
            GUI.BeginClip(board);
            var parentBoard = board;
            board.position = Vector2.zero;
            DrawStage();
            board = parentBoard;
            GUI.EndClip();
            string phase = player.StartsWith("Player", StringComparison.Ordinal) ? player.Substring(6) : player;
            string slideSequence = (slideMilestones & 1) != 0 ? "Enter" : "—";
            if ((slideMilestones & 2) != 0) slideSequence += "  →  Hold";
            if ((slideMilestones & 4) != 0) slideSequence += "  →  Release";
            GUI.Label(new Rect(board.x, board.yMax + 4, board.width, 20),
                "Hold S / Slide  ·  Space / Jump  ·  20:9  ·  " + phase, EditorStyles.centeredGreyMiniLabel);
            GUI.Label(new Rect(board.x, board.yMax + 23, board.width, 20),
                "Last slide: " + slideSequence, EditorStyles.centeredGreyMiniLabel);
        }

        // Run via Unity -batchmode -executeMethod Escape.ChaseArt.ChaseArtPreview.Verify.
        public static void Verify()
        {
            var manifest = Read<Manifest>("ArtManifest");
            var layout = Read<Layout>("PreviewLayout");
            if (manifest == null || layout == null || layout.stages.Length != 3)
                throw new InvalidOperationException("Missing art catalog or three-stage layout.");
            var catalog = manifest.sprites.ToDictionary(asset => asset.name);
            foreach (var info in manifest.sprites)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(info.Path);
                var importer = AssetImporter.GetAtPath(info.Path) as TextureImporter;
                var sub = AssetDatabase.LoadAllAssetsAtPath(info.Path).OfType<Sprite>().OrderBy(sprite => sprite.rect.x).ToArray();
                if (texture == null || importer == null || texture.filterMode != FilterMode.Point || texture.mipmapCount != 1
                    || importer.textureCompression != TextureImporterCompression.Uncompressed
                    || (info.hasTransparency && !importer.DoesSourceTextureHaveAlpha())
                    || texture.width != info.width * info.frameCount || texture.height != info.height || sub.Length != info.frameCount)
                    throw new InvalidOperationException($"Invalid import for {info.name}: {texture?.width}×{texture?.height}, " +
                        $"filter {texture?.filterMode}, mips {texture?.mipmapCount}, compression {importer?.textureCompression}, " +
                        $"requires alpha {info.hasTransparency}, source alpha {importer?.DoesSourceTextureHaveAlpha()}, " +
                        $"slices {sub.Length} of {info.frameCount}.");
                for (int i = 0; i < sub.Length; i++)
                {
                    var sprite = sub[i];
                    if (sprite.pixelsPerUnit != 32 || sprite.rect != new Rect(i*info.width, 0, info.width, info.height)
                        || Vector2.Distance(sprite.pivot, new Vector2(info.width * info.pivotX, info.height * info.pivotY)) > .02f)
                        throw new InvalidOperationException($"Invalid slice or pivot: {sprite.name}.");
                }
            }
            foreach (var item in layout.stages.SelectMany(s => s.items))
                if (!catalog.TryGetValue(item.name, out var info) || item.frame >= info.frameCount)
                    throw new InvalidOperationException("Missing stage sprite " + item.name);
            foreach (var audio in manifest.audio)
                if (AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/" + audio.name + ".wav") == null)
                    throw new InvalidOperationException("Missing audio import " + audio.name);
            Debug.Log($"CHASE ART VERIFIED: {manifest.sprites.Length} textures, {manifest.sprites.Sum(s => s.frameCount)} sprites, " +
                      $"{manifest.audio.Length} audio clips, {layout.stages.Length} layouts.");
        }
    }
}
