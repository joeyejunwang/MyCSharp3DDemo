using Godot;
using System.IO;
using System.IO.Compression;
using System.Text;

public partial class Player3D : CharacterBody3D
{
    [Export] public float Speed = 6.0f;
    [Export] public float JumpVelocity = 5.5f;

    private float _gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();

    public override void _Ready()
    {
        // Quick verification test (remove once confirmed)
        byte[] original = Encoding.UTF8.GetBytes("ZLibStream test from Player3D");
        byte[] compressed = CompressZlib(original);
        byte[] decompressed = DecompressZlib(compressed);

        GD.Print($"ZLib OK | Original: {original.Length}B -> Compressed: {compressed.Length}B -> Restored: {Encoding.UTF8.GetString(decompressed)}");
    }

    public override void _PhysicsProcess(double delta)
    {
        Vector3 velocity = Velocity;

        if (!IsOnFloor())
            velocity.Y -= _gravity * (float)delta;

        if (Input.IsActionJustPressed("ui_accept") && IsOnFloor())
            velocity.Y = JumpVelocity;

        Vector2 inputDir = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        Vector3 direction = new Vector3(inputDir.X, 0, inputDir.Y).Normalized();

        if (direction != Vector3.Zero)
        {
            velocity.X = direction.X * Speed;
            velocity.Z = direction.Z * Speed;
        }
        else
        {
            velocity.X = Mathf.MoveToward(Velocity.X, 0, Speed);
            velocity.Z = Mathf.MoveToward(Velocity.Z, 0, Speed);
        }

        Velocity = velocity;
        MoveAndSlide();
    }

    public static byte[] CompressZlib(byte[] data, CompressionLevel level = CompressionLevel.Optimal)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, level, leaveOpen: true))
        {
            zlib.Write(data, 0, data.Length);
        }
        return output.ToArray();
    }

    public static byte[] DecompressZlib(byte[] compressedData)
    {
        using var input = new MemoryStream(compressedData);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        zlib.CopyTo(output);
        return output.ToArray();
    }
}