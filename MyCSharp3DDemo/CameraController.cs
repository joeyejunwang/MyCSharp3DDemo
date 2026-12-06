using Godot;
using System.Collections.Generic;

public partial class CameraController : Camera3D
{
    [Export] public float BodyScale = 3.5f;
    [Export] public float MoveSpeed = 5.0f;
    [Export] public float FastMultiplier = 2.5f;
    [Export] public float ZoomSpeed = 8.0f;
    [Export] public float ScrollZoomStep = 1.0f;
    [Export] public float RotateSpeed = 1.5f;

    private Transform3D _initialTransform;
    private Vector3 _orbitTarget = new Vector3(0, 2.5f, 0);
    private Vector3 _initialOrbitTarget = new Vector3(0, 2.5f, 0);

    private Button _btnUp;
    private Button _btnDown;
    private Button _btnLeft;
    private Button _btnRight;
    private Button _btnZoomIn;
    private Button _btnZoomOut;
    private Button _btnOrbitLeft;
    private Button _btnOrbitRight;

    public override void _Ready()
    {
        ApplyAnatomyScale();
        _initialTransform = GlobalTransform;
        _initialOrbitTarget = _orbitTarget;
        BuildControlHud();
    }

    private void ApplyAnatomyScale()
    {
        Node3D anatomyRoot = GetParent()?.GetNodeOrNull<Node3D>("ZAnatomy");
        if (anatomyRoot != null)
        {
            anatomyRoot.Scale = Vector3.One * BodyScale;
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        float speed = MoveSpeed * (Input.IsKeyPressed(Key.Shift) ? FastMultiplier : 1.0f);

        Vector3 forward = -GlobalTransform.Basis.Z;
        Vector3 right = GlobalTransform.Basis.X;
        Vector3 up = Vector3.Up;

        Vector3 move = Vector3.Zero;

        if (Input.IsKeyPressed(Key.Left) || Input.IsKeyPressed(Key.A) || _btnLeft.ButtonPressed)
            move -= right;
        if (Input.IsKeyPressed(Key.Right) || Input.IsKeyPressed(Key.D) || _btnRight.ButtonPressed)
            move += right;

        if (Input.IsKeyPressed(Key.Up) || Input.IsKeyPressed(Key.R) || _btnUp.ButtonPressed)
            move += up;
        if (Input.IsKeyPressed(Key.Down) || Input.IsKeyPressed(Key.F) || _btnDown.ButtonPressed)
            move -= up;

        if (move != Vector3.Zero)
        {
            Vector3 displacement = move.Normalized() * speed * dt;
            GlobalPosition += displacement;
            _orbitTarget += displacement;
        }

        float zoom = 0.0f;
        if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Equal) || Input.IsKeyPressed(Key.KpAdd) || Input.IsKeyPressed(Key.Pageup) || _btnZoomIn.ButtonPressed)
            zoom += 1.0f;
        if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Minus) || Input.IsKeyPressed(Key.KpSubtract) || Input.IsKeyPressed(Key.Pagedown) || _btnZoomOut.ButtonPressed)
            zoom -= 1.0f;

        if (zoom != 0.0f)
            GlobalPosition += forward * zoom * ZoomSpeed * dt;

        float yaw = 0.0f;
        if (Input.IsKeyPressed(Key.Q) || _btnOrbitLeft.ButtonPressed)
            yaw += 1.0f;
        if (Input.IsKeyPressed(Key.E) || _btnOrbitRight.ButtonPressed)
            yaw -= 1.0f;

        if (yaw != 0.0f)
        {
            Vector3 offset = GlobalPosition - _orbitTarget;
            offset = offset.Rotated(Vector3.Up, yaw * RotateSpeed * dt);
            GlobalPosition = _orbitTarget + offset;
            LookAt(_orbitTarget, Vector3.Up);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseButton && mouseButton.Pressed)
        {
            Vector3 forward = -GlobalTransform.Basis.Z;
            if (mouseButton.ButtonIndex == MouseButton.WheelUp)
                GlobalPosition += forward * ScrollZoomStep;
            else if (mouseButton.ButtonIndex == MouseButton.WheelDown)
                GlobalPosition -= forward * ScrollZoomStep;
        }
    }

    public void ResetCamera()
    {
        GlobalTransform = _initialTransform;
        _orbitTarget = _initialOrbitTarget;
    }

    private void FocusHeartOnly()
    {
        Node anatomyRoot = GetParent()?.GetNodeOrNull("ZAnatomy");
        if (anatomyRoot == null)
        {
            GD.PrintErr("ZAnatomy node not found.");
            return;
        }

        string[] heartKeywords =
        {
            "heart", "cardiac", "myocard", "epicard", "endocard", "pericard",
            "right atrium", "left atrium", "right ventricle", "left ventricle",
            "atrial appendage", "ascending aorta", "arch of aorta", "aortic arch",
            "pulmonary trunk", "superior vena cava", "inferior vena cava",
            "coronary", "mitral valve", "tricuspid valve", "aortic valve",
            "pulmonary valve", "interventricular septum", "interatrial septum",
            "chordae tendineae", "papillary muscle"
        };

        var allNodes = new List<Node3D>(GetAllNode3Ds(anatomyRoot));
        foreach (Node3D node in allNodes)
        {
            if (node is MeshInstance3D)
                node.Visible = false;
        }

        var revealedMeshes = new List<MeshInstance3D>();

        foreach (Node3D node in allNodes)
        {
            string lowerName = node.Name.ToString().ToLowerInvariant();

            bool isHeartPart = false;
            foreach (string kw in heartKeywords)
            {
                if (lowerName.Contains(kw))
                {
                    isHeartPart = true;
                    break;
                }
            }

            if (isHeartPart)
            {
                SetVisibleWithParents(node, anatomyRoot);

                if (node is MeshInstance3D directMesh)
                    revealedMeshes.Add(directMesh);

                foreach (Node3D descendant in GetAllNode3Ds(node))
                {
                    descendant.Visible = true;
                    if (descendant is MeshInstance3D childMesh && !revealedMeshes.Contains(childMesh))
                        revealedMeshes.Add(childMesh);
                }
            }
        }

        GD.Print($"Heart focus active: revealed {revealedMeshes.Count} heart meshes.");

        if (revealedMeshes.Count > 0)
        {
            FrameMeshes(revealedMeshes);
        }
        else
        {
            var topGroups = new List<string>();
            foreach (Node child in anatomyRoot.GetChildren())
                topGroups.Add(child.Name.ToString());

            var vesselMatches = new List<string>();
            foreach (Node3D n in allNodes)
            {
                string ln = n.Name.ToString().ToLowerInvariant();
                if (ln.Contains("aort") || ln.Contains("vena") || ln.Contains("arter") || ln.Contains("vein") || ln.Contains("organ") || ln.Contains("viscer"))
                    vesselMatches.Add(n.Name.ToString());
                if (vesselMatches.Count >= 20) break;
            }

            GD.Print("Top-level groups in Startup.glb: " + string.Join(", ", topGroups));
            GD.Print("Cardiovascular/visceral matches: " + (vesselMatches.Count > 0 ? string.Join(", ", vesselMatches) : "NONE (Startup.glb may only contain musculoskeletal structures)"));
        }
    }

    private void FrameMeshes(List<MeshInstance3D> meshes)
    {
        bool hasBounds = false;
        Aabb combinedBounds = new Aabb();

        foreach (MeshInstance3D mesh in meshes)
        {
            Aabb localAabb = mesh.GetAabb();
            if (localAabb.Size == Vector3.Zero) continue;

            Transform3D xform = mesh.GlobalTransform;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = localAabb.GetEndpoint(i);
                Vector3 worldCorner = xform * corner;
                if (!hasBounds)
                {
                    combinedBounds = new Aabb(worldCorner, Vector3.Zero);
                    hasBounds = true;
                }
                else
                {
                    combinedBounds = combinedBounds.Expand(worldCorner);
                }
            }
        }

        if (!hasBounds) return;

        Vector3 center = combinedBounds.GetCenter();
        float radius = combinedBounds.Size.Length() * 0.5f;
        float distance = Mathf.Max(radius * 2.5f, 0.8f);

        _orbitTarget = center;
        GlobalPosition = center + new Vector3(0, radius * 0.15f, distance);
        LookAt(center, Vector3.Up);
    }

    private void ShowAllAnatomy()
    {
        Node anatomyRoot = GetParent()?.GetNodeOrNull("ZAnatomy");
        if (anatomyRoot == null) return;

        foreach (Node3D node in GetAllNode3Ds(anatomyRoot))
            node.Visible = true;
    }

    private static void SetVisibleWithParents(Node3D target, Node stopAt)
    {
        Node current = target;
        while (current != null && current != stopAt)
        {
            if (current is Node3D n3d)
                n3d.Visible = true;
            current = current.GetParent();
        }
    }

    private static IEnumerable<Node3D> GetAllNode3Ds(Node root)
    {
        foreach (Node child in root.GetChildren())
        {
            if (child is Node3D n3d)
                yield return n3d;
            foreach (Node3D descendant in GetAllNode3Ds(child))
                yield return descendant;
        }
    }

    private void BuildControlHud()
    {
        var hud = new CanvasLayer();
        AddChild(hud);

        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        margin.GrowHorizontal = Control.GrowDirection.Begin;
        margin.GrowVertical = Control.GrowDirection.Begin;
        margin.AddThemeConstantOverride("margin_right", 20);
        margin.AddThemeConstantOverride("margin_bottom", 20);
        hud.AddChild(margin);

        var panel = new PanelContainer();
        margin.AddChild(panel);

        var innerMargin = new MarginContainer();
        innerMargin.AddThemeConstantOverride("margin_left", 10);
        innerMargin.AddThemeConstantOverride("margin_right", 10);
        innerMargin.AddThemeConstantOverride("margin_top", 10);
        innerMargin.AddThemeConstantOverride("margin_bottom", 10);
        panel.AddChild(innerMargin);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 8);
        innerMargin.AddChild(vbox);

        // Directional D-Pad Grid
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        vbox.AddChild(grid);

        _btnOrbitLeft = CreateHudButton("↺ Q");
        _btnUp = CreateHudButton("▲ Up");
        _btnOrbitRight = CreateHudButton("↻ E");

        _btnLeft = CreateHudButton("◀ Left");
        var btnReset = CreateHudButton("Reset");
        btnReset.Pressed += ResetCamera;
        _btnRight = CreateHudButton("Right ▶");

        grid.AddChild(_btnOrbitLeft);
        grid.AddChild(_btnUp);
        grid.AddChild(_btnOrbitRight);

        grid.AddChild(_btnLeft);
        grid.AddChild(btnReset);
        grid.AddChild(_btnRight);

        grid.AddChild(new Control());
        _btnDown = CreateHudButton("▼ Down");
        grid.AddChild(_btnDown);
        grid.AddChild(new Control());

        // Zoom Row
        var zoomRow = new HBoxContainer();
        zoomRow.AddThemeConstantOverride("separation", 6);
        vbox.AddChild(zoomRow);

        _btnZoomIn = CreateHudButton("Zoom +");
        _btnZoomIn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        _btnZoomOut = CreateHudButton("Zoom -");
        _btnZoomOut.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        zoomRow.AddChild(_btnZoomIn);
        zoomRow.AddChild(_btnZoomOut);

        // Anatomy Layer Row
        var layerRow = new HBoxContainer();
        layerRow.AddThemeConstantOverride("separation", 6);
        vbox.AddChild(layerRow);

        var btnHeart = CreateHudButton("♥ Heart");
        btnHeart.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        btnHeart.Pressed += FocusHeartOnly;

        var btnShowAll = CreateHudButton("Show All");
        btnShowAll.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        btnShowAll.Pressed += ShowAllAnatomy;

        layerRow.AddChild(btnHeart);
        layerRow.AddChild(btnShowAll);
    }

    private static Button CreateHudButton(string label)
    {
        return new Button
        {
            Text = label,
            CustomMinimumSize = new Vector2(68, 36),
            FocusMode = Control.FocusModeEnum.None
        };
    }
}