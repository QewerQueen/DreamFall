using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Content.Client.Cooldown;
using Content.Client.UserInterface.Systems.Inventory.Controls;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client.UserInterface.Controls
{
    public abstract class SlotControl : Control, IEntityControl
    {
        public static int DefaultButtonSize = 64;

        public TextureRect ButtonRect { get; }
        public TextureRect BlockedRect { get; }
        public TextureRect HighlightRect { get; }
        public SpriteView HoverSpriteView { get; }
        public Control AdminOverlays { get; }
        public TextureButton StorageButton { get; }
        public CooldownGraphic CooldownDisplay { get; }

        private SpriteView SpriteView { get; }
        private EntityPrototypeView ProtoView { get; }

        public EntityUid? Entity => SpriteView.Entity;

        private bool _slotNameSet;

        private string _slotName = "";
        public string SlotName
        {
            get => _slotName;
            set
            {
                //this auto registers the button with it's parent container when it's set
                if (_slotNameSet)
                {
                    Log.Warning("Tried to set slotName after init for:" + Name);
                    return;
                }
                _slotNameSet = true;
                if (Parent is IItemslotUIContainer container)
                {
                    container.TryRegisterButton(this, value);
                }
                Name = "SlotButton_" + value;
                _slotName = value;
            }
        }

        public bool Highlight { get => HighlightRect.Visible; set => HighlightRect.Visible = value;}

        public bool Blocked { get => BlockedRect.Visible; set => BlockedRect.Visible = value;}

        private string? _blockedTexturePath;
        public string? BlockedTexturePath
        {
            get => _blockedTexturePath;
            set
            {
                _blockedTexturePath = value;
                BlockedRect.Texture = Theme.ResolveTextureOrNull(_blockedTexturePath)?.Texture;
            }
        }

        private string? _buttonTexturePath;
        public string? ButtonTexturePath
        {
            get => _buttonTexturePath;
            set
            {
                _buttonTexturePath = value;
                UpdateButtonTexture();
            }
        }

        private string? _fullButtonTexturePath;
        public string? FullButtonTexturePath
        {
            get => _fullButtonTexturePath;
            set
            {
                _fullButtonTexturePath = value;
                UpdateButtonTexture();
            }
        }


        private string? _storageTexturePath;
        public string? StorageTexturePath
        {
            get => _buttonTexturePath;
            set
            {
                _storageTexturePath = value;
                StorageButton.TextureNormal = Theme.ResolveTextureOrNull(_storageTexturePath)?.Texture;
            }
        }

        private string? _highlightTexturePath;
        public string? HighlightTexturePath
        {
            get => _highlightTexturePath;
            set
            {
                _highlightTexturePath = value;
                HighlightRect.Texture = Theme.ResolveTextureOrNull(_highlightTexturePath)?.Texture;
            }
        }

        public event Action<GUIBoundKeyEventArgs, SlotControl>? Pressed;
        public event Action<GUIBoundKeyEventArgs, SlotControl>? Unpressed;
        public event Action<GUIBoundKeyEventArgs, SlotControl>? StoragePressed;
        public event Action<GUIMouseHoverEventArgs, SlotControl>? Hover;

        public bool EntityHover => HoverSpriteView.Sprite != null;
        public bool MouseIsHovering;

        public SlotControl()
        {
            IoCManager.InjectDependencies(this);
            Name = "SlotButton_null";
            MinSize = new Vector2(DefaultButtonSize, DefaultButtonSize);
            AddChild(ButtonRect = new TextureRect
            {
                TextureScale = new Vector2(2, 2),
                MouseFilter = MouseFilterMode.Stop
            });
            AddChild(HighlightRect = new TextureRect
            {
                Visible = false,
                TextureScale = new Vector2(2, 2),
                MouseFilter = MouseFilterMode.Ignore
            });

            ButtonRect.OnKeyBindDown += OnButtonPressed;
            ButtonRect.OnKeyBindUp += OnButtonUnpressed;

            AddChild(SpriteView = new SpriteView
            {
                Scale = new Vector2(2, 2),
                SetSize = new Vector2(DefaultButtonSize, DefaultButtonSize),
                OverrideDirection = Direction.South
            });
            AddChild(ProtoView = new EntityPrototypeView
            {
                Visible = false,
                Scale = new Vector2(2, 2),
                SetSize = new Vector2(DefaultButtonSize, DefaultButtonSize),
                OverrideDirection = Direction.South
            });

            AddChild(HoverSpriteView = new SpriteView
            {
                Scale = new Vector2(2, 2),
                SetSize = new Vector2(DefaultButtonSize, DefaultButtonSize),
                OverrideDirection = Direction.South
            });

            AddChild(StorageButton = new TextureButton
            {
                Scale = new Vector2(0.75f, 0.75f),
                HorizontalAlignment = HAlignment.Right,
                VerticalAlignment = VAlignment.Bottom,
                Visible = false,
            });

            AddChild(AdminOverlays = new Control());

            StorageButton.OnKeyBindDown += args =>
            {
                if (args.Function != EngineKeyFunctions.UIClick)
                {
                    OnButtonPressed(args);
                }
            };

            StorageButton.OnPressed += OnStorageButtonPressed;

            ButtonRect.OnMouseEntered += _ =>
            {
                MouseIsHovering = true;
            };
            ButtonRect.OnMouseEntered += OnButtonHover;

            ButtonRect.OnMouseExited += _ =>
            {
                MouseIsHovering = false;
                ClearHover();
            };

            AddChild(CooldownDisplay = new CooldownGraphic
            {
                Visible = false,
            });

            AddChild(BlockedRect = new TextureRect
            {
                TextureScale = new Vector2(2, 2),
                MouseFilter = MouseFilterMode.Stop,
                Visible = false
            });

            HighlightTexturePath = "slot_highlight";
            BlockedTexturePath = "blocked";
        }

        public void ClearHover()
        {
            if (!EntityHover)
                return;

            var tempQualifier = HoverSpriteView.Entity;
            if (tempQualifier != null)
            {
                IoCManager.Resolve<IEntityManager>().QueueDeleteEntity(tempQualifier);
            }

            HoverSpriteView.SetEntity(null);
        }

        /// <summary>
        /// Causes the control to display a placeholder prototype, optionally faded
        /// </summary>
        internal void UseCompactLayout(float side = 40f)
        {
            MinSize = SetSize = new Vector2(side);
            ButtonRect.TextureScale = HighlightRect.TextureScale = BlockedRect.TextureScale = new Vector2(side / 32f);
            SpriteView.Scale = ProtoView.Scale = HoverSpriteView.Scale = new Vector2(side / 32f);
            SpriteView.SetSize = ProtoView.SetSize = HoverSpriteView.SetSize = new Vector2(side);
            StorageButton.Scale = new Vector2(side / 72f);
        }

        public void SetEntity(EntityUid? ent)
        {
            SpriteView.SetEntity(ent);
            SpriteView.Visible = true;
            ProtoView.Visible = false;
            UpdateButtonTexture();
        }

        /// <summary>
        /// Add an overlay to in the admin overlays location
        /// </summary>
        /// <param name="texturePath">The texture path to overlay.</param>
        /// <param name="color">Color to modulate the texture with - if null no modulation.</param>
        public void AddAdminOverlay(ResPath texturePath, Color? color = null)
        {
            AdminOverlays.AddChild(new SimpleSlotOverlay(texturePath.CanonPath, color));
        }

        /// <summary>
        /// Causes the control to display a placeholder prototype, optionally faded
        /// </summary>
        public void SetPrototype(EntProtoId? proto, bool fade)
        {
            ProtoView.SetPrototype(proto);
            SpriteView.Visible = false;
            ProtoView.Visible = true;

            UpdateButtonTexture();

            if (ProtoView.Entity is not { } ent || !fade)
                return;

            var sprites = IoCManager.Resolve<IEntitySystemManager>().GetEntitySystem<SpriteSystem>();
            sprites.SetColor((ent.Owner, ent.Comp1), Color.DarkGray.WithAlpha(0.65f));
        }

        private void UpdateButtonTexture()
        {
            var fullTexture = Theme.ResolveTextureOrNull(_fullButtonTexturePath);
            var texture = Entity.HasValue && fullTexture != null
                ? fullTexture.Texture
                : Theme.ResolveTextureOrNull(_buttonTexturePath)?.Texture;
            var cell = _buttonTexturePath switch
            {
                "Slots/hand_l" => 202,
                "Slots/hand_r" => 203,
                _ => SlotName switch
                {
                    "head" => 28, "mask" => 21, "jumpsuit" => 23, "legs" => 25,
                    "neck" => 26, "gloves" => 29, "shoes" => 30, "belt" => 32,
                    "mouth" => 22, "ring" => 24, "wrists" => 35, "cloak" => 31,
                    "back" or "backLeft" => 33, "outerClothing" => 34, "pocket1" or "pocket2" => 27,
                    _ => -1
                }
            };
            if (cell >= 0)
            {
                var atlas = IoCManager.Resolve<IResourceCache>()
                    .GetResource<TextureResource>("/Textures/_DreamFall/Vanderlin/roguehud.png").Texture;
                if (cell is >= 21 and <= 35)
                {
                    ButtonRect.Modulate = Entity.HasValue ? Color.White : new Color(1.88f, 1.84f, 1.72f);
                    if (Entity.HasValue)
                        cell = 19;
                }
                if (cell is 202 or 203)
                {
                    HighlightRect.Texture = new AtlasTexture(atlas,
                        UIBox2.FromDimensions(new Vector2(32, 0), new Vector2(32)));
                    HighlightRect.Modulate = new Color(1.8f, 1.6f, 1.25f);
                    ButtonRect.Modulate = new Color(1.6f, 1.55f, 1.4f);
                }
                var origin = new Vector2(cell % 20, cell / 20) * 32;
                texture = new AtlasTexture(atlas, UIBox2.FromDimensions(origin, new Vector2(32)));
            }
            ButtonRect.Texture = texture;
        }

        private void OnButtonPressed(GUIBoundKeyEventArgs args)
        {
            Pressed?.Invoke(args, this);
        }

        private void OnButtonUnpressed(GUIBoundKeyEventArgs args)
        {
            Unpressed?.Invoke(args, this);
        }

        private void OnStorageButtonPressed(BaseButton.ButtonEventArgs args)
        {
            if (args.Event.Function == EngineKeyFunctions.UIClick)
            {
                StoragePressed?.Invoke(args.Event, this);
            }
            else
            {
                Pressed?.Invoke(args.Event, this);
            }
        }

        private void OnButtonHover(GUIMouseHoverEventArgs args)
        {
            Hover?.Invoke(args, this);
        }

        protected override void OnThemeUpdated()
        {
            base.OnThemeUpdated();

            StorageButton.TextureNormal = Theme.ResolveTextureOrNull(_storageTexturePath)?.Texture;
            HighlightRect.Texture = Theme.ResolveTextureOrNull(_highlightTexturePath)?.Texture;
            UpdateButtonTexture();
        }

        EntityUid? IEntityControl.UiEntity => Entity;
    }
}
