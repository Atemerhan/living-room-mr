using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LivingRoomMR
{
    public sealed class DesktopBuildDemo : MonoBehaviour
    {
        private const int FloorLayer = 28;
        private const int ObstaclesLayer = 29;
        private const int BuildingsLayer = 30;
        private DesktopRound round;
        private Camera view;
        private BuildController builder;
        private BuildDefinition definition;
        private int placedCount;
        private bool focused = true;

        private void Start()
        {
            var cameraObject = new GameObject("Demo Camera");
            cameraObject.transform.SetParent(transform, false);
            view = cameraObject.AddComponent<Camera>();
            view.transform.position = new Vector3(3.2f, 3.1f, -4.1f);
            view.transform.LookAt(new Vector3(0f, 0.25f, 0f));
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.075f, 0.105f, 0.14f);

            var lightObject = new GameObject("Demo Directional Light");
            lightObject.transform.SetParent(transform, false);
            Light key = lightObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.15f;
            key.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            GameObject floor = Box("Floor", Vector3.zero, new Vector3(4.4f, 0.14f, 3.6f),
                FloorLayer, new Color(0.32f, 0.41f, 0.47f));
            floor.AddComponent<BuildSurface>().Configure(BuildSurface.Kind.Floor,
                BuildSurface.Rectangle(4.4f, 3.6f));
            GameObject table = Box("Table", new Vector3(-0.95f, 0.72f, 0.3f),
                new Vector3(1.45f, 0.72f, 0.84f), ObstaclesLayer, new Color(0.62f, 0.43f, 0.25f));
            table.AddComponent<BuildSurface>().Configure(BuildSurface.Kind.Table,
                BuildSurface.Rectangle(1.45f, 0.84f));
            Box("Sofa proxy", new Vector3(0.45f, 0.55f, -0.65f),
                new Vector3(1.45f, 0.55f, 0.72f), ObstaclesLayer, new Color(0.36f, 0.49f, 0.56f));

            var root = new GameObject("Placed objects");
            root.transform.SetParent(transform, false);
            definition = ScriptableObject.CreateInstance<BuildDefinition>();
            definition.definitionId = "demo-tower";
            definition.size = new Vector3(0.24f, 0.34f, 0.38f);
            definition.prefab = Box("Demo Tower", Vector3.zero, definition.size, BuildingsLayer,
                new Color(0.88f, 0.68f, 0.28f), extendsUpward: true);
            definition.prefab.SetActive(false);
            builder = gameObject.AddComponent<BuildController>();
            int collidable = (1 << FloorLayer) | (1 << ObstaclesLayer) | (1 << BuildingsLayer);
            builder.Configure(definition, collidable, collidable, BuildingsLayer, root.transform);
            round = gameObject.AddComponent<DesktopRound>();
            round.Configure(builder, root.transform);
            builder.Placed += CountPlacement;
            Physics.SyncTransforms();
        }

        private void Update()
        {
            if (view == null)
                return;
            if (!focused)
            {
                builder.CancelPreview();
                return;
            }

            Vector2 pointer;
            bool held;
            bool rotate;
            bool cancel;
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            if (mouse == null)
            {
                builder.CancelPreview();
                return;
            }
            pointer = mouse.position.ReadValue();
            held = mouse.leftButton.isPressed;
            rotate = keyboard != null && keyboard.rKey.wasPressedThisFrame;
            cancel = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
            pointer = Input.mousePosition;
            held = Input.GetMouseButton(0);
            rotate = Input.GetKeyDown(KeyCode.R);
            cancel = Input.GetKeyDown(KeyCode.Escape);
#endif
            bool overHud = pointer.x < 470 && Screen.height - pointer.y < 155;
            builder.SetUiCaptured(overHud || !round.Preparing);
            if (cancel)
            {
                builder.CancelPreview();
                return;
            }
            if (rotate)
                builder.RotateClockwise();
            builder.BeginFrame(view.ScreenPointToRay(pointer), view.pixelRect.Contains(pointer), held);
        }

        private GameObject Box(string objectName, Vector3 top, Vector3 size, int layer, Color color,
            bool extendsUpward = false)
        {
            var root = new GameObject(objectName) { layer = layer };
            root.transform.SetParent(transform, false);
            root.transform.position = top;
            Vector3 center = Vector3.up * (size.y * (extendsUpward ? 0.5f : -0.5f));
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = size;
            collider.center = center;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.GetComponent<Collider>().enabled = false;
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = center;
            visual.transform.localScale = size;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_Color", color);
            visual.GetComponent<Renderer>().SetPropertyBlock(properties);
            return root;
        }

        private void CountPlacement(BuildDefinition _, GameObject placed, BuildSurface surface)
        {
            round.ArmTower(placed);
            placed.name = $"Tower {++placedCount} ({surface.SurfaceKind})";
        }

        private void OnGUI()
        {
            if (round == null) return;
            if (round.DrawControls()) placedCount = 0;
            GUI.Box(new Rect(12f, 12f, 380f, 70f),
                $"Hold LMB to preview, drag, release to place\nR rotates 90 degrees. Esc cancels.\nPlaced: {placedCount}   {builder.Status}");
        }

        private void OnApplicationFocus(bool hasFocus) => focused = hasFocus;

        private void OnDestroy()
        {
            if (builder != null)
                builder.Placed -= CountPlacement;
            if (definition != null)
                Destroy(definition);
        }
    }
}
