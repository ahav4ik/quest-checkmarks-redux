using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[assembly: AssemblyVersion("1.5.0.0")]

namespace Ahav4ik.Spt.QuestCheckmarksRedux
{
    [BepInPlugin(Id, "ahav4ik-QuestCheckmarksRedux", "1.5.0")]
    [BepInIncompatibility("local.codex.spt.sharperquestcheckmarks")]
    [BepInDependency("com.zgfuedkx.allquestscheckmarks", "1.4.0")]
    [BepInDependency("com.grifm0le.interface11backport", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.bepis.bepinex.configurationmanager", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInProcess("EscapeFromTarkov.exe")]
    public sealed partial class Plugin : BaseUnityPlugin
    {
        private const string Id = "com.ahav4ik.questcheckmarksredux";
        private const string RedrawnStyle = "Новые галочки";
        private const string OriginalStyle = "Исходная форма";
        private static readonly string[] PackNames =
        {
            "Символы", "Контур", "Плашки", "Галочка в круге", "Маленькая галочка", "Оригинал"
        };
        private static readonly string[] EnglishPackNames =
        {
            "Symbols", "Outline", "Badges", "Circle Check", "Small Check", "Original"
        };
        private static readonly string[] EnglishGlyphSettings =
        {
            "01 Found in raid", "02 Active quest", "03 Future quest · found in raid",
            "04 Future quest · not found in raid", "05 Needed by squad", "06 Enough items",
            "07 Collector", "08 Completed trader quests"
        };
        private static readonly string[] GlyphSettings =
        {
            "01 Найдено в рейде", "02 Активный квест", "03 Будущий квест · из рейда",
            "04 Будущий квест · не из рейда", "05 Нужно отряду", "06 Уже достаточно",
            "07 Коллекционер", "08 Выполненные задания у торговцев"
        };
        private static readonly int[] ScaleTenths = Enumerable.Range(10, 11)
            .Concat(Enumerable.Range(5, 16).Select(halfSteps => halfSteps * 5)).ToArray();
        private static readonly string[] Choices = ScaleTenths
            .Select(value => (value / 10m).ToString("0.0", CultureInfo.InvariantCulture)).ToArray();
        private static Plugin active;
        private readonly ConditionalWeakTable<Image, Checkmark> registered = new ConditionalWeakTable<Image, Checkmark>();
        private readonly List<WeakReference<Image>> images = new List<WeakReference<Image>>();
        private readonly Dictionary<Texture2D, Texture2D> textures = new Dictionary<Texture2D, Texture2D>();
        private readonly Dictionary<GlyphKey, Texture2D> glyphTextures = new Dictionary<GlyphKey, Texture2D>();
        private ConfigEntry<string> resolution;
        private ConfigEntry<string> style;
        private SettingsLocalization localization;
        private int languagePending;
        private readonly ConfigEntry<string>[] glyphOptions = new ConfigEntry<string>[GlyphSettings.Length];
        private readonly ArtPack[] glyphPacks = new ArtPack[GlyphSettings.Length];
        private Harmony harmony;
        private int scale = 10;
        private int pending;
        private int registrations;
        private bool redraw;

        private sealed class Checkmark
        {
            internal Glyph Selected;
            internal Glyph Visible;
            internal bool Trader;
            internal bool Reward;
            internal ItemPosition Position;
        }

        private struct GlyphKey : IEquatable<GlyphKey>
        {
            internal int Sprite;
            internal Glyph Kind;
            internal ArtPack Pack;

            public bool Equals(GlyphKey other)
            {
                return Sprite == other.Sprite && Kind == other.Kind && Pack == other.Pack;
            }

            public override bool Equals(object other)
            {
                return other is GlyphKey && Equals((GlyphKey)other);
            }

            public override int GetHashCode()
            {
                return ((Sprite * 397) ^ (int)Kind) * 397 ^ (int)Pack;
            }
        }

        private void Awake()
        {
            try
            {
                string legacy = Path.Combine(Paths.ConfigPath, "local.codex.spt.sharperquestcheckmarks.cfg");
                if (MigrateLegacyConfiguration(Config.ConfigFilePath, legacy))
                {
                    Config.Reload();
                    Logger.LogInfo("Imported settings from Sharper Quest Checkmarks.");
                }
            }
            catch (Exception error)
            {
                Logger.LogWarning("Could not import legacy settings: " + error.Message);
            }
            localization = new SettingsLocalization(Config);
            BindCheckmarkSettings();
            localization.Language.SettingChanged += LanguageChanged;
            scale = SelectedScale();
            redraw = IsRedrawnStyle(style.Value);
            UpdatePackChoices();
            harmony = new Harmony(Id);
            try
            {
                InstallPatches(harmony);
                resolution.SettingChanged += ResolutionChanged;
                style.SettingChanged += ResolutionChanged;
                foreach (ConfigEntry<string> option in glyphOptions) option.SettingChanged += ResolutionChanged;
                horizontal.SettingChanged += ResolutionChanged;
                vertical.SettingChanged += ResolutionChanged;
                rewardOption.SettingChanged += ResolutionChanged;
                active = this;
                StartPositionTracking();
            }
            catch (Exception error)
            {
                harmony.UnpatchSelf();
                Logger.LogError("Could not enable Quest Checkmarks Redux: " + error);
            }
        }

        private void BindCheckmarkSettings()
        {
            resolution = localization.Bind("Галочки", "Разрешение галочек", "Checkmarks", "Checkmark resolution", "1.0",
                "1.0 uses the original texture. Up to 10.0 multiplies texture resolution on each axis. Applies immediately without changing the icon's size on screen.",
                "1.0 — исходная текстура. До 10.0 — множитель разрешения по каждой стороне. Меняется сразу. Размер значка на экране сохраняется.",
                new AcceptableValueList<string>(Choices));
            style = localization.BindChoice("Галочки", "Стиль галочек", "Checkmarks", "Checkmark style",
                new[] { RedrawnStyle, OriginalStyle }, new[] { "New checkmarks", "Original shape" },
                "New icon geometry or an upscale of the original shape. Applies at resolutions above 1.0.",
                "Новая геометрия или апскейл исходных галочек. Стиль применяется при разрешении выше 1.0.");
            for (int i = 0; i < glyphOptions.Length; i++)
            {
                glyphOptions[i] = localization.BindChoice("Паки значков", GlyphSettings[i], "Icon packs", EnglishGlyphSettings[i],
                    PackNames, EnglishPackNames,
                    "Select a pack for this status only. Original restores the source texture for this checkmark.",
                    "Выбор только для этого статуса. «Оригинал» возвращает исходную текстуру для выбранной метки.");
            }
            BindPositionSettings();
            BindRewardSettings();
        }

        internal static bool MigrateLegacyConfiguration(string destination, string legacy)
        {
            if (File.Exists(destination) || !File.Exists(legacy)) return false;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(destination)));
            File.Copy(legacy, destination, false);
            return true;
        }

        private int SelectedScale()
        {
            return ScaleForChoice(resolution.Value);
        }

        internal static int ScaleForChoice(string choice)
        {
            int index = Array.IndexOf(Choices, choice);
            return index >= 0 ? ScaleTenths[index] : 10;
        }

        internal static void InstallPatches(Harmony patcher)
        {
            Type panel = AccessTools.TypeByName("EFT.UI.DragAndDrop.QuestItemViewPanel");
            if (panel == null) throw new MissingMemberException("QuestItemViewPanel");
            FieldInfo image = AccessTools.DeclaredField(panel, "_questIconImage");
            MethodInfo show = AccessTools.DeclaredMethod(panel, "Show");
            if (image == null || image.FieldType != typeof(Image) || show == null)
                throw new MissingMemberException(panel.FullName, "Show / _questIconImage");

            MethodInfo classify = AccessTools.DeclaredMethod(
                AccessTools.TypeByName("AllQuestsCheckmarks.Patches.QuestItemViewPanelPatch"), "Prefix");
            if (classify == null) throw new MissingMethodException("All Quests Checkmarks", "QuestItemViewPanelPatch.Prefix");
            patcher.Patch(classify, transpiler: new HarmonyMethod(typeof(Plugin), "ObserveStatus"));
            patcher.Patch(show,
                prefix: new HarmonyMethod(typeof(Plugin), "ResetCheckmark") { priority = Priority.First },
                postfix: new HarmonyMethod(typeof(Plugin), "RegisterCheckmark") { priority = Priority.Last });
            patcher.Patch(AccessTools.DeclaredMethod(typeof(Graphic), "UpdateMaterial", Type.EmptyTypes),
                transpiler: new HarmonyMethod(typeof(Plugin), "UseCheckmarkTexture"));
            InstallTraderPatches(patcher);
            InstallRewardPatches(patcher);
            itemViewType = AccessTools.TypeByName("EFT.UI.DragAndDrop.ItemView");
        }

        private static void ResetCheckmark(Image ____questIconImage)
        {
            Plugin owner = active;
            if (owner == null || ____questIconImage == null) return;
            owner.GetCheckmark(____questIconImage).Selected = Glyph.Original;
        }

        private Checkmark GetCheckmark(Image image)
        {
            Checkmark checkmark;
            if (registered.TryGetValue(image, out checkmark)) return checkmark;
            checkmark = new Checkmark();
            registered.Add(image, checkmark);
            images.Add(new WeakReference<Image>(image));
            if ((++registrations & 127) == 0) PruneImages(false);
            return checkmark;
        }

        private static void RegisterCheckmark(Image ____questIconImage, Sprite ____questItemSprite)
        {
            Plugin owner = active;
            Image image = ____questIconImage;
            if (owner == null || image == null) return;
            Checkmark checkmark = owner.GetCheckmark(image);
            owner.PositionItemMark(image, checkmark);
            Glyph kind = checkmark.Selected;
            if (kind == Glyph.Active && ____questItemSprite != null && image.overrideSprite == ____questItemSprite)
                kind = Glyph.ActiveGold;
            if (checkmark.Visible == kind) return;
            checkmark.Visible = kind;
            if (owner.scale > 10 && owner.redraw) image.SetMaterialDirty();
        }

        private static IEnumerable<CodeInstruction> ObserveStatus(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var code = instructions.ToList();
            int index = code.FindIndex(op =>
            {
                MethodInfo method = op.operand as MethodInfo;
                return method != null && method.Name == "GetCheckmarkStatus" && method.ReturnType.IsEnum;
            });
            ParameterInfo[] parameters = __originalMethod.GetParameters();
            ParameterInfo image = parameters.Single(parameter => parameter.Name == "____questIconImage" && parameter.ParameterType == typeof(Image));
            ParameterInfo item = parameters.Single(parameter => parameter.Name == "item");
            MethodInfo fir = AccessTools.PropertyGetter(item.ParameterType, "MarkedAsSpawnedInSession");
            if (index < 0 || fir == null) throw new MissingMethodException("All Quests Checkmarks status classification");
            Type statusType = ((MethodInfo)code[index].operand).ReturnType;
            // Read enum values by name so a reordered enum doesn't remap any badges.
            statuses = Enum.GetValues(statusType).Cast<object>().ToDictionary(
                value => Convert.ToInt32(value), value => value.ToString());
            code.InsertRange(index + 1, new[]
            {
                new CodeInstruction(OpCodes.Dup),
                new CodeInstruction(OpCodes.Ldarg_S, (byte)image.Position),
                new CodeInstruction(OpCodes.Ldarg_S, (byte)item.Position),
                new CodeInstruction(OpCodes.Callvirt, fir),
                new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(Plugin), "RecordStatus"))
            });
            return code;
        }

        private static Dictionary<int, string> statuses;

        private static void RecordStatus(int status, Image image, bool foundInRaid)
        {
            Plugin owner = active;
            string name;
            if (owner == null || image == null || !statuses.TryGetValue(status, out name)) return;
            owner.GetCheckmark(image).Selected = CheckmarkArt.ForStatus(name, foundInRaid);
        }

        private static IEnumerable<CodeInstruction> UseCheckmarkTexture(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo setTexture = AccessTools.DeclaredMethod(typeof(CanvasRenderer), "SetTexture", new[] { typeof(Texture) });
            List<CodeInstruction> code = instructions.ToList();
            int index = code.FindIndex(op => op.Calls(setTexture));
            if (index < 0) throw new MissingMethodException("Graphic.UpdateMaterial", "CanvasRenderer.SetTexture");
            CodeInstruction loadGraphic = new CodeInstruction(OpCodes.Ldarg_0);
            loadGraphic.labels.AddRange(code[index].labels);
            code[index].labels.Clear();
            code.Insert(index, loadGraphic);
            code.Insert(index + 1, new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(Plugin), "SelectTexture")));
            return code;
        }

        private static Texture SelectTexture(Texture original, Graphic graphic)
        {
            Plugin owner = active;
            Image image = graphic as Image;
            Checkmark marker;
            if (owner == null || owner.scale == 10 || ReferenceEquals(image, null) ||
                !owner.registered.TryGetValue(image, out marker) || marker.Reward) return original;
            return owner.ResolveCheckmarkTexture(original, image, marker);
        }

        private Texture ResolveCheckmarkTexture(Texture original, Image image, Checkmark marker)
        {
            if (marker.Trader && marker.Visible != Glyph.TraderDone) return original;

            Texture2D source = original as Texture2D;
            Sprite sprite = image.overrideSprite;
            if (source == null || sprite == null || sprite.texture != source || sprite.associatedAlphaSplitTexture != null)
                return original;

            if (marker.Visible != Glyph.Original)
            {
                ArtPack pack = glyphPacks[PackIndex(marker.Visible)];
                if (pack == ArtPack.Original) return source;
                if (redraw)
                {
                    Texture2D drawn = GetGlyphTexture(source, sprite, marker.Visible, pack);
                    if (drawn != null) return drawn;
                }
            }

            Texture2D result;
            if (textures.TryGetValue(source, out result)) return result != null ? result : original;
            int width = PixelSize(source.width, scale);
            int height = PixelSize(source.height, scale);
            if (textures.Count >= 16 || width > 1024 || height > 1024 ||
                width > SystemInfo.maxTextureSize || height > SystemInfo.maxTextureSize)
                return original;

            try
            {
                result = MakeTexture(source, width, height, scale);
                Logger.LogInfo(string.Format("Checkmark texture {0}: {1}x{2} -> {3}x{4}",
                    source.name, source.width, source.height, width, height));
            }
            catch (Exception error)
            {
                Logger.LogWarning("Checkmark kept its original texture: " + error.Message);
                result = null;
            }
            textures.Add(source, result);
            return result != null ? result : original;
        }

        private Texture2D GetGlyphTexture(Texture2D source, Sprite sprite, Glyph glyph, ArtPack pack)
        {
            var key = new GlyphKey { Sprite = sprite.GetInstanceID(), Kind = glyph, Pack = pack };
            Texture2D result;
            if (glyphTextures.TryGetValue(key, out result)) return result;
            int width = PixelSize(source.width, scale);
            int height = PixelSize(source.height, scale);
            if (glyphTextures.Count >= 40 || width > 1024 || height > 1024 ||
                width > SystemInfo.maxTextureSize || height > SystemInfo.maxTextureSize ||
                (sprite.packed && sprite.packingRotation != SpritePackingRotation.None))
                return null;

            try
            {
                Vector4 uv = DataUtility.GetOuterUV(sprite);
                Color32[] pixels = CheckmarkArt.DrawPack(glyph, pack, width, height, uv);
                result = UploadTexture(source, width, height, pixels);
            }
            catch (Exception error)
            {
                Logger.LogWarning("Checkmark kept its original shape: " + error.Message);
                result = null;
            }
            glyphTextures.Add(key, result);
            return result;
        }

        internal static int PixelSize(int original, int tenths)
        {
            return (original * tenths + 5) / 10;
        }

        private static Texture2D MakeTexture(Texture2D source, int width, int height, int scale)
        {
            Color32[] raw = ReadPixels(source);
            Color32[] enhanced = Resample.Enhance(raw, source.width, source.height, width, height, scale);
            return UploadTexture(source, width, height, enhanced);
        }

        private static Texture2D UploadTexture(Texture2D source, int width, int height, Color32[] pixels)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false, !source.isDataSRGB)
            {
                name = "ahav4ik-QuestCheckmarksRedux: " + source.name,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
                wrapModeU = source.wrapModeU,
                wrapModeV = source.wrapModeV
            };
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                return texture;
            }
            catch
            {
                Destroy(texture);
                throw;
            }
        }

        private static Color32[] ReadPixels(Texture2D source)
        {
            if (source.isReadable)
            {
                try { return source.GetPixels32(0); }
                catch (UnityException) { }
            }
            RenderTexture previousBuffer = RenderTexture.active;
            bool previousSrgb = GL.sRGBWrite;
            RenderTexture buffer = null;
            Texture2D readable = null;
            try
            {
                buffer = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32,
                    source.isDataSRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
                GL.sRGBWrite = buffer.sRGB;
                Graphics.Blit(source, buffer);
                RenderTexture.active = buffer;
                readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, !source.isDataSRGB);
                readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
                return readable.GetPixels32(0);
            }
            finally
            {
                RenderTexture.active = previousBuffer;
                GL.sRGBWrite = previousSrgb;
                if (buffer != null) RenderTexture.ReleaseTemporary(buffer);
                if (readable != null) Destroy(readable);
            }
        }

        private void ResolutionChanged(object sender, EventArgs args)
        {
            Interlocked.Exchange(ref pending, 1);
        }

        private void LateUpdate()
        {
            if (Interlocked.Exchange(ref languagePending, 0) != 0)
            {
                localization.ApplyLanguage();
                RefreshSettingsWindow();
            }
            if (Interlocked.Exchange(ref pending, 0) != 0)
            {
                int next = SelectedScale();
                bool nextStyle = IsRedrawnStyle(style.Value);
                bool packsChanged = UpdatePackChoices();
                bool nextRewards = rewardOption.Value;
                if (packsChanged || next != scale || nextStyle != redraw || nextRewards != applyToRewards)
                {
                    scale = next;
                    redraw = nextStyle;
                    applyToRewards = nextRewards;
                    RefreshCheckmarks();
                }
                if (ReadPositionSettings())
                {
                    ApplyItemPositions();
                    positionLayoutDirty = true;
                }
            }
        }

        internal static int PackIndex(Glyph glyph)
        {
            switch (glyph)
            {
                case Glyph.Active:
                case Glyph.ActiveGold: return 1;
                case Glyph.Future: return 2;
                case Glyph.FutureNonFir: return 3;
                case Glyph.Squad: return 4;
                case Glyph.Enough: return 5;
                case Glyph.Collector: return 6;
                case Glyph.TraderDone: return 7;
                default: return 0;
            }
        }

        private bool UpdatePackChoices()
        {
            bool changed = false;
            for (int i = 0; i < glyphPacks.Length; i++)
            {
                var next = (ArtPack)Math.Max(0, SettingsLocalization.ChoiceIndex(glyphOptions[i].Value, PackNames, EnglishPackNames));
                changed |= next != glyphPacks[i];
                glyphPacks[i] = next;
            }
            return changed;
        }

        private void RefreshCheckmarks()
        {
            PruneImages(true);
            foreach (Texture2D texture in textures.Values)
                if (texture != null) Object.Destroy(texture);
            textures.Clear();
            foreach (Texture2D texture in glyphTextures.Values)
                if (texture != null) Object.Destroy(texture);
            glyphTextures.Clear();
        }

        private void PruneImages(bool refresh)
        {
            for (int i = images.Count - 1; i >= 0; --i)
            {
                Image image;
                if (!images[i].TryGetTarget(out image) || image == null) images.RemoveAt(i);
                else if (refresh) image.SetMaterialDirty();
            }
        }

        private void OnDestroy()
        {
            if (localization != null) localization.Language.SettingChanged -= LanguageChanged;
            if (resolution != null) resolution.SettingChanged -= ResolutionChanged;
            if (style != null) style.SettingChanged -= ResolutionChanged;
            foreach (ConfigEntry<string> option in glyphOptions)
                if (option != null) option.SettingChanged -= ResolutionChanged;
            if (horizontal != null) horizontal.SettingChanged -= ResolutionChanged;
            if (vertical != null) vertical.SettingChanged -= ResolutionChanged;
            if (rewardOption != null) rewardOption.SettingChanged -= ResolutionChanged;
            StopPositionTracking();
            horizontalPosition = verticalPosition = 0;
            ApplyItemPositions();
            if (active == this) active = null;
            if (harmony != null) harmony.UnpatchSelf();
            RefreshCheckmarks();
        }
    }
}
