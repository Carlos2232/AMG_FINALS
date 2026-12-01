using System.Collections.Generic;
using UnityEngine;

public enum BoxType
{
    Player,
    Ground,
    Obstacle,
    Instakill,
    Goal,
    Enemy,
    PowerupFireball,
    PowerupExtraLife,
    PowerupInvincibility,
    FireballProjectile,
    RewardBox
}

public class RewardBlockEntity
{
    public int Id;
    public Vector3 BasePosition;
    public Vector3 Scale;
    public BoxType RewardType;
    public bool IsUsed = false;
    public float BumpTimer = 0f;
}

public class EnemyEntity
{
    public int Id;
    public Vector3 Position;
    public Vector3 Scale;
    public float MinX;
    public float MaxX;
    public float Speed;
    public int Direction = 1;
    public bool IsAlive = true;
}

public class FireballEntity
{
    public int Id;
    public Vector3 Position;
    public Vector3 Scale = new Vector3(0.45f, 0.45f, 0.45f);
    public float Speed = 16f;
    public int Direction;
    public float Lifetime = 3f;
    public bool IsActive = true;
}

public class PowerupEntity
{
    public int Id;
    public Vector3 Position;
    public Vector3 Scale = new Vector3(0.8f, 0.8f, 0.8f);
    public BoxType Type;
    public bool IsCollected = false;
}

public class BoxWorld
{
    public List<Matrix4x4> StandardMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> HazardMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> GoalMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> EnemyMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> FireballPowerupMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> ExtraLifeMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> InvincibilityMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> RewardBlockMatrices { get; } = new List<Matrix4x4>();

    public Dictionary<int, BoxType> BoxTypes { get; } = new Dictionary<int, BoxType>();
    public List<EnemyEntity> Enemies { get; } = new List<EnemyEntity>();
    public List<PowerupEntity> Powerups { get; } = new List<PowerupEntity>();
    public List<FireballEntity> Fireballs { get; } = new List<FireballEntity>();
    public List<RewardBlockEntity> RewardBlocks { get; } = new List<RewardBlockEntity>();

    public int PlayerId { get; private set; } = -1;

    private readonly float width;
    private readonly float height;
    private readonly float depth;
    private int playerMatrixIndex = -1;

    public BoxWorld(float width, float height, float depth)
    {
        this.width = width;
        this.height = height;
        this.depth = depth;
    }

    public void CreatePlayer(Vector3 position)
    {
        PlayerId = AddBox(position, Quaternion.identity, Vector3.one, ScaledSize(Vector3.one), BoxType.Player);
        playerMatrixIndex = StandardMatrices.Count - 1;
    }

    public void BuildMarioLevel(float z)
    {
        // Main Ground that has a hole in the middle
        AddStaticBox(new Vector3(10f, -2f, z), new Vector3(30f, 1f, 3f), BoxType.Ground);
        AddStaticBox(new Vector3(48f, -2f, z), new Vector3(36f, 1f, 3f), BoxType.Ground);

        // Platforms and Obstacles
        AddStaticBox(new Vector3(6f, -0.5f, z), new Vector3(2f, 2f, 2f), BoxType.Obstacle);
        AddStaticBox(new Vector3(14f, 1.5f, z), new Vector3(5f, 0.8f, 2f), BoxType.Obstacle);
        AddStaticBox(new Vector3(21f, 0f, z), new Vector3(2f, 3f, 2f), BoxType.Obstacle);
        AddStaticBox(new Vector3(38f, 1.5f, z), new Vector3(6f, 0.8f, 2f), BoxType.Obstacle);
        AddStaticBox(new Vector3(46f, 3.5f, z), new Vector3(5f, 0.8f, 2f), BoxType.Obstacle);
        AddStaticBox(new Vector3(54f, -0.25f, z), new Vector3(2.5f, 2.5f, 2f), BoxType.Obstacle);

        // Hazards
        AddStaticBox(new Vector3(27.5f, -3.5f, z), new Vector3(6f, 0.5f, 3f), BoxType.Instakill);
        AddStaticBox(new Vector3(34f, -1.2f, z), new Vector3(1.5f, 0.6f, 2f), BoxType.Instakill);
        AddStaticBox(new Vector3(42f, -1.2f, z), new Vector3(1.5f, 0.6f, 2f), BoxType.Instakill);

        // Goal
        AddStaticBox(new Vector3(62f, 1f, z), new Vector3(1.5f, 5f, 1.5f), BoxType.Goal);

        // Enemies
        SpawnEnemy(new Vector3(12f, -1f, z), minX: 8f, maxX: 19f, speed: 3.5f);
        SpawnEnemy(new Vector3(38f, -1f, z), minX: 35.5f, maxX: 40.5f, speed: 3f);
        SpawnEnemy(new Vector3(48f, -1f, z), minX: 44f, maxX: 52f, speed: 4.5f);

        // Reward Blocks
        SpawnRewardBox(new Vector3(3f, 1.8f, z), BoxType.PowerupFireball);
        SpawnRewardBox(new Vector3(14f, 4.3f, z), BoxType.PowerupExtraLife);
        SpawnRewardBox(new Vector3(38f, 4.3f, z), BoxType.PowerupInvincibility);
    }

    public void AddStaticBox(Vector3 position, Vector3 scale, BoxType type)
    {
        AddBox(position, Quaternion.identity, scale, ScaledSize(scale), type);
    }

    public void SpawnRewardBox(Vector3 position, BoxType rewardType)
    {
        Vector3 scale = new Vector3(1.1f, 1.1f, 1.1f);
        int id = CollisionManager.Instance.RegisterCollider(position, ScaledSize(scale), false);
        BoxTypes[id] = BoxType.RewardBox;

        RewardBlocks.Add(new RewardBlockEntity
        {
            Id = id,
            BasePosition = position,
            Scale = scale,
            RewardType = rewardType
        });
    }

    public void TriggerRewardBox(int blockId)
    {
        for (int i = 0; i < RewardBlocks.Count; i++)
        {
            RewardBlockEntity block = RewardBlocks[i];
            if (block.Id == blockId && !block.IsUsed)
            {
                block.IsUsed = true;
                block.BumpTimer = 0.2f;
                BoxTypes[blockId] = BoxType.Obstacle;

                Vector3 spawnPos = block.BasePosition + new Vector3(0f, 1.15f, 0f);
                SpawnPowerup(spawnPos, block.RewardType);
                break;
            }
        }
    }

    public void SpawnEnemy(Vector3 position, float minX, float maxX, float speed)
    {
        Vector3 scale = new Vector3(1f, 1f, 1f);
        int id = CollisionManager.Instance.RegisterCollider(position, ScaledSize(scale), false);
        BoxTypes[id] = BoxType.Enemy;

        Enemies.Add(new EnemyEntity
        {
            Id = id,
            Position = position,
            Scale = scale,
            MinX = minX,
            MaxX = maxX,
            Speed = speed
        });
    }

    public void SpawnPowerup(Vector3 position, BoxType powerupType)
    {
        Vector3 scale = new Vector3(0.8f, 0.8f, 0.8f);
        int id = CollisionManager.Instance.RegisterCollider(position, ScaledSize(scale), false);
        BoxTypes[id] = powerupType;

        Powerups.Add(new PowerupEntity
        {
            Id = id,
            Position = position,
            Scale = scale,
            Type = powerupType
        });
    }

    public void SpawnFireball(Vector3 position, int direction)
    {
        Vector3 scale = new Vector3(0.45f, 0.45f, 0.45f);
        int id = CollisionManager.Instance.RegisterCollider(position, ScaledSize(scale), false);
        BoxTypes[id] = BoxType.FireballProjectile;

        Fireballs.Add(new FireballEntity
        {
            Id = id,
            Position = position,
            Scale = scale,
            Direction = direction
        });
    }

    public void KillEnemy(int enemyId)
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            if (Enemies[i].Id == enemyId && Enemies[i].IsAlive)
            {
                Enemies[i].IsAlive = false;
                CollisionManager.Instance.RemoveCollider(enemyId);
                BoxTypes.Remove(enemyId);
                break;
            }
        }
    }

    public void CollectPowerup(int powerupId)
    {
        for (int i = 0; i < Powerups.Count; i++)
        {
            if (Powerups[i].Id == powerupId && !Powerups[i].IsCollected)
            {
                Powerups[i].IsCollected = true;
                CollisionManager.Instance.RemoveCollider(powerupId);
                BoxTypes.Remove(powerupId);
                break;
            }
        }
    }

    public void UpdateEntities(float deltaTime)
    {
        // Enemies left/right movement
        EnemyMatrices.Clear();
        for (int i = 0; i < Enemies.Count; i++)
        {
            EnemyEntity enemy = Enemies[i];
            if (!enemy.IsAlive) continue;

            enemy.Position.x += enemy.Direction * enemy.Speed * deltaTime;
            if (enemy.Position.x >= enemy.MaxX)
            {
                enemy.Position.x = enemy.MaxX;
                enemy.Direction = -1;
            }
            else if (enemy.Position.x <= enemy.MinX)
            {
                enemy.Position.x = enemy.MinX;
                enemy.Direction = 1;
            }

            Matrix4x4 mat = Matrix4x4.TRS(enemy.Position, Quaternion.identity, enemy.Scale);
            EnemyMatrices.Add(mat);
            CollisionManager.Instance.UpdateCollider(enemy.Id, enemy.Position, ScaledSize(enemy.Scale));
            CollisionManager.Instance.UpdateMatrix(enemy.Id, mat);
        }

        // Powerups and sort into their own color batches
        FireballPowerupMatrices.Clear();
        ExtraLifeMatrices.Clear();
        InvincibilityMatrices.Clear();

        Quaternion spinRot = Quaternion.Euler(0f, Time.time * 120f, 0f);
        for (int i = 0; i < Powerups.Count; i++)
        {
            PowerupEntity p = Powerups[i];
            if (p.IsCollected) continue;

            Matrix4x4 mat = Matrix4x4.TRS(p.Position, spinRot, p.Scale);
            CollisionManager.Instance.UpdateMatrix(p.Id, mat);

            if (p.Type == BoxType.PowerupFireball) FireballPowerupMatrices.Add(mat);
            else if (p.Type == BoxType.PowerupExtraLife) ExtraLifeMatrices.Add(mat);
            else if (p.Type == BoxType.PowerupInvincibility) InvincibilityMatrices.Add(mat);
        }

        RewardBlockMatrices.Clear();
        for (int i = 0; i < RewardBlocks.Count; i++)
        {
            RewardBlockEntity block = RewardBlocks[i];
            Vector3 currentPos = block.BasePosition;

            if (block.BumpTimer > 0f)
            {
                block.BumpTimer -= deltaTime;
                float bumpOffset = Mathf.Sin((block.BumpTimer / 0.2f) * Mathf.PI) * 0.35f;
                currentPos.y += bumpOffset;
            }

            Matrix4x4 mat = Matrix4x4.TRS(currentPos, Quaternion.identity, block.Scale);
            CollisionManager.Instance.UpdateCollider(block.Id, currentPos, ScaledSize(block.Scale));
            CollisionManager.Instance.UpdateMatrix(block.Id, mat);

            if (!block.IsUsed)
            {
                RewardBlockMatrices.Add(mat);
            }
            else
            {
                GoalMatrices.Add(mat);
            }
        }

        // Fireballs in a straight line and check enemy/wall hits
        for (int i = Fireballs.Count - 1; i >= 0; i--)
        {
            FireballEntity fb = Fireballs[i];
            fb.Lifetime -= deltaTime;
            fb.Position.x += fb.Direction * fb.Speed * deltaTime;

            if (fb.Lifetime <= 0f)
            {
                RemoveFireball(i);
                continue;
            }

            if (CollisionManager.Instance.CheckCollision(fb.Id, fb.Position, out List<int> hitIds))
            {
                bool destroyed = false;
                foreach (int hitId in hitIds)
                {
                    if (hitId == PlayerId) continue;
                    BoxType hitType = GetBoxType(hitId);

                    if (hitType == BoxType.Enemy)
                    {
                        KillEnemy(hitId);
                        destroyed = true;
                        break;
                    }
                    else if (hitType == BoxType.Ground || hitType == BoxType.Obstacle || hitType == BoxType.RewardBox)
                    {
                        destroyed = true;
                        break;
                    }
                }

                if (destroyed)
                {
                    RemoveFireball(i);
                    continue;
                }
            }

            Matrix4x4 mat = Matrix4x4.TRS(fb.Position, Quaternion.identity, fb.Scale);
            FireballPowerupMatrices.Add(mat);
            CollisionManager.Instance.UpdateCollider(fb.Id, fb.Position, ScaledSize(fb.Scale));
            CollisionManager.Instance.UpdateMatrix(fb.Id, mat);
        }
    }

    private void RemoveFireball(int index)
    {
        int id = Fireballs[index].Id;
        CollisionManager.Instance.RemoveCollider(id);
        BoxTypes.Remove(id);
        Fireballs.RemoveAt(index);
    }

    public void MovePlayer(Vector3 visualPosition, Vector3 visualScale)
    {
        Matrix4x4 matrix = Matrix4x4.TRS(visualPosition, Quaternion.identity, visualScale);
        StandardMatrices[playerMatrixIndex] = matrix;

        Vector3 physicsPosition = visualPosition - new Vector3(0f, (visualScale.y - 1f) * 0.5f, 0f);
        CollisionManager.Instance.UpdateCollider(PlayerId, physicsPosition, ScaledSize(Vector3.one));
        CollisionManager.Instance.UpdateMatrix(PlayerId, matrix);
    }

    public BoxType GetBoxType(int id)
    {
        return BoxTypes.TryGetValue(id, out BoxType type) ? type : BoxType.Obstacle;
    }

    private Vector3 ScaledSize(Vector3 scale) => new Vector3(width * scale.x, height * scale.y, depth * scale.z);

    private int AddBox(Vector3 position, Quaternion rotation, Vector3 scale, Vector3 colliderSize, BoxType type)
    {
        bool isPlayer = (type == BoxType.Player);
        int id = CollisionManager.Instance.RegisterCollider(position, colliderSize, isPlayer);
        BoxTypes[id] = type;

        Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);

        if (type == BoxType.Instakill) HazardMatrices.Add(matrix);
        else if (type == BoxType.Goal) GoalMatrices.Add(matrix);
        else StandardMatrices.Add(matrix);

        CollisionManager.Instance.UpdateMatrix(id, matrix);
        return id;
    }
}