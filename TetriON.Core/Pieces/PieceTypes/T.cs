using System.Drawing;
using TetriON.Core.Board;
using TetriON.Core.Game;
using TetriON.Shared.Utilities;

namespace TetriON.Core.Pieces.PieceTypes;

public class T : Tetromino {

    private readonly Color _color = Color.Purple;
    private const string ShapeName = "T";
    private readonly byte _id = GetTileId(ShapeName);
    private int _rotation;
    private Point _lastKickOffset;

    private bool[][] _matrix = [
        [false, true, false],
        [true, true, true],
        [false, false, false]
    ];

    private readonly Dictionary<int, bool[][]> _rotations = new() {
        [0] = [ // T facing up
            [false, true, false],
            [true, true, true],
            [false, false, false]
        ],
        [1] = [ // T facing right
            [false, true, false],
            [false, true, true],
            [false, true, false]
        ],
        [2] = [ // T facing down
            [false, false, false],
            [true, true, true],
            [false, true, false]
        ],
        [3] = [ // T facing left
            [false, true, false],
            [true, true, false],
            [false, true, false]
        ]
    };


    public override (Point? position, bool tSpin) Rotate(Grid grid, Point currentPoint, RotationDirection direction) {
        var oldRotation = RotationState;
        var newRotation = (oldRotation + (int)direction + 4) % 4;
        var newMatrix = _rotations[newRotation];
        var settings = grid.Game.Settings;

        // First, try to rotate in place (no wall kick)
        if (grid.CanPlaceTetromino(currentPoint, newMatrix)) {
            // Rotation successful without wall kick
            RotationState = newRotation;
            _rotation = newRotation;
            _matrix = newMatrix;
            LastKickOffset = new Point(0, 0);

            var pivot = GetRotationCenter(currentPoint);
            var isTSpin = DetectSpin(grid, pivot, oldRotation, settings);

            //TetriON.DebugLog($"T-piece: In-place rotation to ({currentPoint.X}, {currentPoint.Y}), pivot: ({pivot.X}, {pivot.Y}), T-spin: {isTSpin}");
            return (currentPoint, isTSpin);
        }

        // If in-place rotation failed, try wall kicks
        if (!settings.EnableWallKicks) {
            Logger.Log($"T-piece: Rotation failed - wall kicks disabled", Logger.LogLevel.Info);
            return (null, false);
        }
        var newPosition = grid.TryWallKick(currentPoint, newMatrix, oldRotation, newRotation, false);
        if (newPosition.HasValue) {
            var kickOffset = new Point(newPosition.Value.X - currentPoint.X, newPosition.Value.Y - currentPoint.Y);
            LastKickOffset = kickOffset;

            RotationState = newRotation;
            _rotation = newRotation;
            _matrix = newMatrix;

            // Check for T-Spin (only happens with wall kicks)
            var pivot = GetRotationCenter(newPosition.Value);
            var isTSpin = DetectSpin(grid, pivot, oldRotation, settings);

            //TetriON.DebugLog($"T-piece: Wall kick successful to ({newPosition.Value.X}, {newPosition.Value.Y}), pivot: ({pivot.X}, {pivot.Y}), T-spin: {isTSpin}");
            return (newPosition.Value, isTSpin);
        }

        //TetriON.DebugLog($"T-piece: Rotation failed - wall kick returned null");
        return (null, false);
    }


    /// <summary>
    /// Whether the last detected T-Spin was a Mini. Only meaningful when Rotate reported a spin.
    /// </summary>
    public bool IsMiniSpin { get; private set; }

    /// <summary>
    /// Classifies the rotation that just succeeded. Minis count as spins only when enabled.
    /// </summary>
    private bool DetectSpin(Grid grid, Point pivot, int oldRotation, GameSettings settings) {
        IsMiniSpin = false;
        if (!settings.EnableTSpins && !settings.EnableAllSpins) return false;
        if (!CheckTSpin(grid, pivot)) return false;

        IsMiniSpin = IsMini(grid, pivot, oldRotation);
        return !IsMiniSpin || settings.EnableTSpinMini;
    }

    /// <summary>
    /// A T-Spin is a Mini when one of the two corners beside the nose is empty,
    /// unless a quarter turn got there with the 1x2 kick, which always counts as a full spin.
    /// </summary>
    private bool IsMini(Grid grid, Point pivot, int oldRotation) {
        bool isQuarterTurn = Math.Abs(_rotation - oldRotation) != 2;
        if (isQuarterTurn && Math.Abs(_lastKickOffset.X) == 1 && Math.Abs(_lastKickOffset.Y) == 2) return false;

        (Point first, Point second) = _rotation switch {
            0 => (new Point(-1, -1), new Point(1, -1)), // up
            1 => (new Point(1, -1), new Point(1, 1)),   // right
            2 => (new Point(-1, 1), new Point(1, 1)),   // down
            _ => (new Point(-1, -1), new Point(-1, 1))  // left
        };
        return grid.IsCellEmpty(pivot.X + first.X, pivot.Y + first.Y)
            || grid.IsCellEmpty(pivot.X + second.X, pivot.Y + second.Y);
    }

    private static bool CheckTSpin(Grid grid, Point pivot) {
        var corners = new Point[] {
        new(-1, -1), // Top-left (A)
        new(1, -1),  // Top-right (B)
        new(-1, 1),  // Bottom-left (C)
        new(1, 1)    // Bottom-right (D)
    };

        var filled = new bool[4];
        for (int i = 0; i < 4; i++) {
            var checkX = pivot.X + corners[i].X;
            var checkY = pivot.Y + corners[i].Y;

            filled[i] = !grid.IsCellEmpty(checkX, checkY);
        }

        int filledCount = filled.Count(f => f);
        return filledCount >= 3;
    }

    /// <summary>
    /// Override rotation center for T-piece (specification requirement)
    /// </summary>
    public override Point GetRotationCenter(Point position) {
        // T-piece rotation center is at (1, 1) in the 3x3 matrix
        var center = new Point(position.X + 1, position.Y + 1);
        //TetriON.DebugLog($"GetRotationCenter: position=({position.X},{position.Y}) -> center=({center.X},{center.Y})");
        return center;
    }

    public override byte Id => _id;

    public override Color Color => _color;

    public override string Shape => ShapeName;

    public override bool[][] Matrix => _matrix;

    public override int RotationState {
        get => _rotation;
        set { _rotation = value; _matrix = _rotations[_rotation]; }
    }

    public override void ResetOrientation() {
        _rotation = 0;
        _matrix = _rotations[_rotation];
    }

    public override Point LastKickOffset {
        get => _lastKickOffset;
        set => _lastKickOffset = value;
    }

    public override IReadOnlyDictionary<int, bool[][]> Rotations => _rotations;
}
