using System;
using System.Collections.Generic;
using UnityEngine;

namespace CupheadBothead.Source;

public class PathFinder
{
    public PathFinder()
    {
        floorY = Level.Current.Ground;
        leftWallX = Level.Current.Left;
        rightWallX = Level.Current.Right;
        speed = Motor.properties.moveSpeed;
        jumpPower = Motor.jumpPower;
        maxY = Motor.properties.maxSpeedY;
        fallRate = maxY / (Motor.properties.timeToMaxY * 60f);
        yEase = Motor.properties.yEase;
        maxJumpHold = Motor.properties.jumpHoldMax;
        dashSpeed = Motor.properties.dashSpeed;
        dashDuration = Motor.properties.dashTime;

        Plugin.Log(
            $"\n===== PLAYER PHYSICS =====\n" +
            $"floorY: {floorY}\n" +
            $"leftWallX: {leftWallX}\n" +
            $"rightWallX: {rightWallX}\n" +
            $"speed: {speed}\n" +
            $"jumpPower: {jumpPower}\n" +
            $"maxSpeedY: {maxY}\n" +
            $"timeToMaxY: {Motor.properties.timeToMaxY}\n" +
            $"fallRate: {fallRate}\n" +
            $"yEase: {yEase}\n" +
            $"margin: {margin}\n" +
            $"maxJumpHold: {maxJumpHold}\n" +
            $"dashSpeed: {dashSpeed}\n" +
            $"dashDuration: {dashDuration}\n" +
            $"==========================");
    }

    public int DirectionToInt(Direction dir)
    {
        return dir switch
        {
            Direction.Left => -1,
            Direction.Right => 1,
            _ => 0
        };
    }

    public Direction IntToDirection(int i)
    {
        if (i < 0)
        {
            return Direction.Left;
        }
        else if (i == 0)
        {
            return Direction.Neutral;
        }
        else
        {
            return Direction.Right;
        }
    }

    sealed class Node : IComparable<Node>
    {
        public State S;
        public Node Parent;
        public Input Action;
        public int Depth, Id;
        public float G, F;
        public int CompareTo(Node other)
        {
            int c = F.CompareTo(other.F);
            if (c != 0) return c;
            c = other.Depth.CompareTo(Depth);
            return c != 0 ? c : Id.CompareTo(other.Id);
        }
    }

    public Input[] Plan(State start, Vector2 halfSize, IEnumerable<Collider2D> activeColliders)
    {
        half = halfSize;
        if (margin <= 0
            || half.x <= 0
            || half.y <= 0
            || rightWallX - leftWallX < 2 * half.x)
        {
            throw new ArgumentException("Sprawdź hitbox, granice i Margin.");
        }

        hazards.Clear();
        foreach (Collider2D col in activeColliders)
        {
            if (col == null || !col.isActiveAndEnabled)
            {
                continue;
            }

            Bounds bounds = col.bounds;
            hazards.Add(Rect.MinMaxRect(bounds.min.x - half.x, bounds.min.y - half.y,
                                        bounds.max.x + half.x, bounds.max.y + half.y));
        }

        Node root = new() { S = start };
        PriorityQueue queueOpen = new();
        queueOpen.Enqueue(root);

        int serial = 0;
        Node best = root;
        while (best.Depth < maxDepth)
        {
            Node next = null;
            for (int i = 0; i < choices.Length; i++)
            {
                Node child = Expand(best, i, ++serial);
                if (child != null && (next == null || child.F < next.F))
                {
                    next = child;
                }
            }

            best = next;
        }

        Node node;
        for (int n = 0; n < maxExpanded && queueOpen.Count > 0; n++)
        {
            node = queueOpen.Dequeue();
            if (node.F >= best.G)
            {
                break;
            }

            for (int i = 0; i < choices.Length; i++)
            {
                Node child = Expand(node, i, ++serial);
                if (child != null && child.F < best.G)
                {
                    if (child.Depth == maxDepth)
                    {
                        best = child;
                    }
                    else
                    {
                        queueOpen.Enqueue(child);
                    }
                }
            }
        }

        Input[] plan = new Input[maxDepth];
        node = best;
        while (node.Parent != null)
        {
            plan[node.Depth - 1] = node.Action;
            node = node.Parent;
        }

        return plan;
    }

    private float MinX => leftWallX + half.x;
    private float MaxX => rightWallX - half.x;

    Node Expand(Node parent, int index, int id)
    {
        State s = parent.S;
        Input a = choices[index];
        // Trwający unik musi dobiec końca. Przy ścianie można skakać pionowo.
        if (!s.IsDashing && ((a.x < 0 && s.pos.x <= MinX + .01f) ||
                              (a.x > 0 && s.pos.x >= MaxX - .01f))) return null;
        if (s.IsDashing)
        {
            if (index != 0) return null;
            a = new Input(DirectionToInt(s.direction));
        }
        else if (a.dash)
        {
            if (!s.CanDash) return null;
            s.dashReady = false;
            s.dashRemaining = dashDuration;
            s.direction = IntToDirection(a.x);
            if (!s.isGrounded) s.isDashUsed = true;
            s.jumpRemaining = s.rawY = 0;
        }
        else if (a.jump)
        {
            if (s.isGrounded)
            {
                s.isGrounded = false;
                if (!s.jumpReady) return null;
                s.jumpReady = false;
                s.rawY = jumpPower;
                s.jumpRemaining = maxJumpHold;
            }
            else if (!s.CanExtendJump) return null;
        }
        else s.jumpRemaining = 0;

        float cost = a.x == 0 ? 0 : .02f;
        if (a.x != 0)
        {
            if (s.direction == IntToDirection(-a.x)) cost += .08f;
            s.direction = IntToDirection(a.x);
        }

        // Koszt utraty części zasięgu nowego uniku przez ścianę.
        if (a.dash && dashSpeed * dashDuration > 0f)
        {
            float room = a.x < 0 ? s.pos.x - MinX : MaxX - s.pos.x;
            cost += 20f * (1f - Mathf.Clamp01(room / (dashSpeed * dashDuration)));
        }
        float peak = 0;
        for (int j = 0; j < Substeps; j++)
        {
            Vector2 before = s.pos;
            float dt = Dt / Substeps;
            float dash = Mathf.Min(dt, s.dashRemaining);
            s.dashRemaining = Mathf.Max(0, s.dashRemaining - dash);
            if (s.dashRemaining < .00001f) s.dashRemaining = 0;
            float free = dt - dash;
            s.pos.x = Mathf.Clamp(before.x + a.x * (dashSpeed * dash + speed * free),
                                      MinX, MaxX);
            if (!s.isGrounded && free > 0)
            {
                // HandleJumping -> HandleFalling -> VelocityManager.Total.
                // rawY rośnie w dół, pozycja w świecie rośnie w górę.
                if (s.jumpRemaining > 0f)
                {
                    s.rawY = jumpPower;
                    s.jumpRemaining = Mathf.Max(0f, s.jumpRemaining - free);
                }
                s.rawY = Mathf.Clamp(s.rawY + fallRate * free, -10f, 1f);
                float vy = EaseUtils.Ease(yEase, maxY, -maxY, s.rawY * .5f + .5f);
                s.pos.y += vy * free;
                if (vy <= 0f && s.pos.y <= floorY + half.y)
                {
                    s.pos.y = floorY + half.y;
                    s.isGrounded = true;
                    s.jumpReady = true;
                    s.isDashUsed = false;
                    s.rawY = s.jumpRemaining = 0;
                }
            }
            peak = Mathf.Max(peak, Risk(before, s.pos));
            if (!s.isGrounded) cost += (s.jumpRemaining > 0 ? .002f : .004f) / Substeps;
            if (s.isDashUsed || dash > 0) cost += .05f / Substeps;
        }

        s.dashReady = !s.IsDashing && !s.isDashUsed;

        float wallDistance = Mathf.Min(s.pos.x - MinX, MaxX - s.pos.x);
        cost += .35f * (1f - Mathf.Clamp01(wallDistance / (margin * 1.6f)));

        float g = parent.G + cost + peak;
        int depth = parent.Depth + 1;
        float h = depth == maxDepth ? 0 : Risk(s.pos, s.pos);
        return new Node
        {
            S = s,
            Parent = parent,
            Action = a,
            Depth = depth,
            G = g,
            F = g + h,
            Id = id
        };
    }

    float Risk(Vector2 a, Vector2 b)
    {
        Vector2 lo = Vector2.Min(a, b), hi = Vector2.Max(a, b);
        float nearestSq = margin * margin;
        foreach (Rect r in hazards)
        {
            float dx = Mathf.Max(0, Mathf.Max(r.xMin - hi.x, lo.x - r.xMax));
            float dy = Mathf.Max(0, Mathf.Max(r.yMin - hi.y, lo.y - r.yMax));
            float sq = dx * dx + dy * dy;
            if (sq == 0) return 10000;
            nearestSq = Mathf.Min(nearestSq, sq);
        }
        float proximity = 1 - Mathf.Sqrt(nearestSq) / margin;
        return 10 * proximity * proximity;
    }

    public float floorY;
    public float leftWallX;
    public float rightWallX;
    public float speed;
    public float jumpPower, maxY, fallRate;
    public EaseUtils.EaseType yEase;
    public float maxJumpHold;
    public float dashSpeed;
    public float dashDuration;
    public const float DefaultMargin = 100f;
    public float margin = DefaultMargin;
    public int maxExpanded = 2000;
    public const int maxDepth = 20;

    private Vector2 half;

    private const float Dt = .05f;
    private const int Substeps = 5;
    private readonly List<Rect> hazards = [];
    private static readonly Input[] choices = [
        new(0), new(-1), new(1),
        new(0,true), new(-1,true), new(1,true),
        new(-1,false,true), new(1,false,true)
    ];

    private AbstractPlayerController Player => Main.player;
    private LevelPlayerMotor Motor => Main.motor;

    public struct State
    {
        public Vector2 pos;
        public float rawY;
        public float jumpRemaining;
        public float dashRemaining;
        public Direction direction;
        public bool isGrounded, jumpReady;
        public bool isDashUsed;
        public bool dashReady;

        public readonly bool IsDashing => dashRemaining > 0f;
        public readonly bool CanDash => dashReady && !IsDashing && !isDashUsed;
        public readonly bool CanExtendJump => !isGrounded
            && !IsDashing
            && rawY < 0f
            && jumpRemaining > 0f;
    }

    private class PriorityQueue
    {
        public void Enqueue(Node node)
        {
            nodes.Add(node);
            int i = nodes.Count - 1;

            while (i > 0)
            {
                int parent = (i - 1) / 2;

                if (nodes[i].CompareTo(nodes[parent]) >= 0)
                {
                    break;
                }

                Swap(i, parent);
                i = parent;
            }
        }

        public Node Dequeue()
        {
            Node result = nodes[0];

            int last = nodes.Count - 1;
            nodes[0] = nodes[last];
            nodes.RemoveAt(last);

            int i = 0;
            while (true)
            {
                int left = 2 * i + 1;
                int right = 2 * i + 2;
                int best = i;

                if (left < nodes.Count
                    && nodes[left].CompareTo(nodes[best]) < 0)
                {
                    best = left;
                }

                if (right < nodes.Count
                    && nodes[right].CompareTo(nodes[best]) < 0)
                {
                    best = right;
                }

                if (best == i)
                {
                    break;
                }

                Swap(i, best);
                i = best;
            }

            return result;
        }

        private void Swap(int a, int b)
        {
            Node temp = nodes[a];
            nodes[a] = nodes[b];
            nodes[b] = temp;
        }

        public int Count => nodes.Count;

        private readonly List<Node> nodes = [];
    }
}
