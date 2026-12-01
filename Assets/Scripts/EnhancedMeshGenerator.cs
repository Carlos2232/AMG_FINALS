using UnityEngine;

public class EnhancedMeshGenerator : MonoBehaviour
{
    [Header("Rendering")]
    public Material material;
    public Material hazardMaterial;
    public Material goalMaterial;
    public Material enemyMaterial;

    [Header("Ability & Block Materials")]
    public Material rewardBlockMaterial;   // Yellow block
    public Material fireballMaterial;      // Orange Fireballs
    public Material extraLifeMaterial;     // Green 
    public Material invincibilityMaterial; // Cyan Super Star

    public float width = 1f;
    public float height = 1f;
    public float depth = 1f;

    [Header("Player")]
    public float movementSpeed = 8f;
    public float gravity = 15f;
    public float jumpForce = 18f;

    [Header("Camera")]
    public PlayerCameraFollow cameraFollow;

    [Header("World Layout")]
    public float constantZPosition = 0f;

    public BoxWorld World { get; private set; }
    public PlayerController Player { get; private set; }

    private InstancedBoxRenderer standardRenderer;
    private InstancedBoxRenderer hazardRenderer;
    private InstancedBoxRenderer goalRenderer;
    private InstancedBoxRenderer enemyRenderer;
    private InstancedBoxRenderer rewardBlockRenderer;
    private InstancedBoxRenderer fireballRenderer;
    private InstancedBoxRenderer extraLifeRenderer;
    private InstancedBoxRenderer invincibilityRenderer;

    void Start()
    {
        SetupCamera();

        Mesh mesh = CubeMeshBuilder.Build(width, height, depth);
        standardRenderer = new InstancedBoxRenderer(mesh, material);
        hazardRenderer = new InstancedBoxRenderer(mesh, hazardMaterial != null ? hazardMaterial : material);
        goalRenderer = new InstancedBoxRenderer(mesh, goalMaterial != null ? goalMaterial : material);
        enemyRenderer = new InstancedBoxRenderer(mesh, enemyMaterial != null ? enemyMaterial : material);
        rewardBlockRenderer = new InstancedBoxRenderer(mesh, rewardBlockMaterial != null ? rewardBlockMaterial : material);
        fireballRenderer = new InstancedBoxRenderer(mesh, fireballMaterial != null ? fireballMaterial : material);
        extraLifeRenderer = new InstancedBoxRenderer(mesh, extraLifeMaterial != null ? extraLifeMaterial : material);
        invincibilityRenderer = new InstancedBoxRenderer(mesh, invincibilityMaterial != null ? invincibilityMaterial : material);

        World = new BoxWorld(width, height, depth);

        Vector3 playerStart = new Vector3(0f, 1f, constantZPosition);
        World.CreatePlayer(playerStart);
        World.BuildMarioLevel(constantZPosition);

        Player = new PlayerController(World, cameraFollow, playerStart, movementSpeed, gravity, jumpForce);
    }

    void Update()
    {
        World.UpdateEntities(Time.deltaTime);
        Player.Tick(Time.deltaTime);

        Camera cam = Camera.main;
        standardRenderer.Render(World.StandardMatrices, cam);
        hazardRenderer.Render(World.HazardMatrices, cam);
        goalRenderer.Render(World.GoalMatrices, cam);
        enemyRenderer.Render(World.EnemyMatrices, cam);
        rewardBlockRenderer.Render(World.RewardBlockMatrices, cam);
        fireballRenderer.Render(World.FireballPowerupMatrices, cam);
        extraLifeRenderer.Render(World.ExtraLifeMatrices, cam);
        invincibilityRenderer.Render(World.InvincibilityMatrices, cam);
    }

    private void SetupCamera()
    {
        if (cameraFollow != null) return;

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraFollow = mainCamera.GetComponent<PlayerCameraFollow>();
            if (cameraFollow == null)
            {
                cameraFollow = mainCamera.gameObject.AddComponent<PlayerCameraFollow>();
            }
        }
        else
        {
            GameObject cameraObj = new GameObject("PlayerCamera");
            Camera cam = cameraObj.AddComponent<Camera>();
            cameraFollow = cameraObj.AddComponent<PlayerCameraFollow>();
            cam.tag = "MainCamera";
        }

        cameraFollow.offset = new Vector3(0, 1.5f, -15f);
        cameraFollow.smoothSpeed = 0.12f;
    }
}