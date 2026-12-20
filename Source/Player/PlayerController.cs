using Godot;
using LogJamGame.Components;

namespace LogJamGame.Player;

/// <summary>
/// Oficjalny gracz: pływa w czterech kierunkach z bezwładnością i oporem wody,
/// celuje myszką, a balast pozwala schodzić w dół szybciej niż wynurzać się w górę.
/// Kamera podąża za graczem z lekkim opóźnieniem, a celownik jest rysowany na ekranie.
/// </summary>
public partial class PlayerController : CharacterBody2D
{
    public const string GroupName = "player";

    [Export] private float _acceleration = 1100f;
    [Export] private float _maxSpeed = 260f;
    [Export] private float _drag = 3.2f;
    [Export(PropertyHint.Range, "1,3,0.05")]
    private float _ballastDownMultiplier = 1.5f;

    [Export] private float _aimTurnSpeedDegrees = 450f;
    [Export] private float _aimGuideLength = 120f;
    [Export] private float _reticleRadius = 10f;
    [Export] private float _reticleWidth = 2f;
    [Export] private Color _aimGuideColor = new(1f, 1f, 1f, 0.12f);
    [Export] private Color _reticleColor = new(0.75f, 1f, 1f, 0.9f);
    [Export] private bool _hideOsCursor = true;

    [Export] private float _cameraSmoothingSpeed = 8f;

    private Camera2D _camera;
    private Input.MouseModeEnum _previousMouseMode = Input.MouseModeEnum.Visible;
    private bool _cursorHidden;

    protected Vector2 AimDirection { get; private set; } = Vector2.Right;

    public override void _Ready()
    {
        AddToGroup(GroupName);
        CollisionLayer = CollisionLayers.Player;
        CollisionMask = CollisionLayers.World;

        SetupCamera();

        if (_hideOsCursor)
        {
            _previousMouseMode = Input.MouseMode;
            Input.MouseMode = Input.MouseModeEnum.Hidden;
            _cursorHidden = true;
        }
    }

    public override void _ExitTree()
    {
        if (!_cursorHidden)
        {
            return;
        }

        Input.MouseMode = _previousMouseMode;
        _cursorHidden = false;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector2 input = ReadMoveInput();

        UpdateAim(GetGlobalMousePosition() - GlobalPosition, dt);
        ApplySwimMovement(input, dt);
        MoveAndSlide();
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawAimGuide();
        DrawReticle();
    }

    protected Vector2 ReadMoveInput()
    {
        // Klawisze czytamy wprost, żeby gracz nie wymagał zmian w Input Map.
        Vector2 input = Vector2.Zero;

        if (Input.IsPhysicalKeyPressed(Key.W))
        {
            input.Y -= 1f;
        }

        if (Input.IsPhysicalKeyPressed(Key.S))
        {
            input.Y += 1f;
        }

        if (Input.IsPhysicalKeyPressed(Key.A))
        {
            input.X -= 1f;
        }

        if (Input.IsPhysicalKeyPressed(Key.D))
        {
            input.X += 1f;
        }

        return input.LengthSquared() > 1f ? input.Normalized() : input;
    }

    protected void UpdateAim(Vector2 toMouse, float dt)
    {
        if (toMouse.LengthSquared() <= 1f)
        {
            // Zerowy wektor zdarza się, gdy kursor leży dokładnie na graczu — wtedy zostaje poprzedni kierunek.
            return;
        }

        // Celownik obraca się ograniczoną prędkością, więc szybkie ruchy myszką go „gubią”.
        float maxStep = Mathf.DegToRad(_aimTurnSpeedDegrees) * dt;
        float step = Mathf.Clamp(Mathf.AngleDifference(AimDirection.Angle(), toMouse.Angle()), -maxStep, maxStep);
        AimDirection = AimDirection.Rotated(step);
    }

    protected void ApplySwimMovement(Vector2 input, float dt)
    {
        Vector2 thrust = input;

        if (thrust.Y > 0f)
        {
            // Balast zalany w dół daje mocniejszy ciąg niż wypompowywanie wody przy wynurzaniu.
            thrust.Y *= _ballastDownMultiplier;
        }

        Velocity += thrust * _acceleration * dt;
        Velocity *= Mathf.Exp(-_drag * dt);

        float speedLimit = Velocity.Y > 0f ? _maxSpeed * _ballastDownMultiplier : _maxSpeed;
        Velocity = Velocity.LimitLength(speedLimit);
    }

    private void SetupCamera()
    {
        _camera = GetNodeOrNull<Camera2D>("Camera2D");

        if (_camera == null)
        {
            _camera = new Camera2D { Name = "Camera2D" };
            AddChild(_camera);
        }

        _camera.PositionSmoothingEnabled = true;
        _camera.PositionSmoothingSpeed = _cameraSmoothingSpeed;
        _camera.MakeCurrent();
    }

    private void DrawAimGuide()
    {
        DrawLine(Vector2.Zero, AimDirection * _aimGuideLength, _aimGuideColor, 2f);
    }

    private void DrawReticle()
    {
        Vector2 center = ToLocal(GetGlobalMousePosition());
        float gap = _reticleRadius * 0.4f;
        float length = _reticleRadius * 0.9f;
        Vector2 horizontal = new(_reticleRadius + length, 0f);
        Vector2 vertical = new(0f, _reticleRadius + length);

        DrawArc(center, _reticleRadius, 0f, Mathf.Tau, 24, _reticleColor, _reticleWidth, true);
        DrawLine(center - horizontal, center - new Vector2(gap, 0f), _reticleColor, _reticleWidth, true);
        DrawLine(center + new Vector2(gap, 0f), center + horizontal, _reticleColor, _reticleWidth, true);
        DrawLine(center - vertical, center - new Vector2(0f, gap), _reticleColor, _reticleWidth, true);
        DrawLine(center + new Vector2(0f, gap), center + vertical, _reticleColor, _reticleWidth, true);
        DrawCircle(center, _reticleWidth, _reticleColor);
    }
}
