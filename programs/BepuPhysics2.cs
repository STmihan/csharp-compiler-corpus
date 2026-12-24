using System;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.CollisionDetection;
using BepuPhysics.Constraints;
using BepuUtilities;
using BepuUtilities.Memory;

struct NoCallbacks : INarrowPhaseCallbacks
{
    public void Initialize(Simulation simulation) { }
    public bool AllowContactGeneration(int workerIndex, CollidableReference a, CollidableReference b, ref float speculativeMargin) => true;
    public bool AllowContactGeneration(int workerIndex, CollidablePair pair, int childIndexA, int childIndexB) => true;
    public bool ConfigureContactManifold<TManifold>(int workerIndex, CollidablePair pair, ref TManifold manifold, out PairMaterialProperties pairMaterial) where TManifold : unmanaged, IContactManifold<TManifold>
    {
        pairMaterial = new PairMaterialProperties(1f, 2f, new SpringSettings(30, 1));
        return true;
    }
    public bool ConfigureContactManifold(int workerIndex, CollidablePair pair, int childIndexA, int childIndexB, ref ConvexContactManifold manifold) => true;
    public void Dispose() { }
}

struct GravityIntegrator : IPoseIntegratorCallbacks
{
    public AngularIntegrationMode AngularIntegrationMode => AngularIntegrationMode.Nonconserving;
    public bool AllowSubstepsForUnconstrainedBodies => false;
    public bool IntegrateVelocityForKinematics => false;
    public void Initialize(Simulation simulation) { }
    public void PrepareForIntegration(float dt) { }
    public void IntegrateVelocity(Vector<int> bodyIndices, Vector3Wide position, QuaternionWide orientation, BodyInertiaWide localInertia, Vector<int> integrationMask, int workerIndex, Vector<float> dt, ref BodyVelocityWide velocity)
    {
        velocity.Linear.Y -= dt * new Vector<float>(10f);
    }
}

class Program
{
    static void Main()
    {
        using var pool = new BufferPool();
        using var sim = Simulation.Create(pool, new NoCallbacks(), new GravityIntegrator(), new SolveDescription(4, 1));
        var sphere = new Sphere(1f);
        var inertia = sphere.ComputeInertia(1f);
        var handle = sim.Bodies.Add(BodyDescription.CreateDynamic(new Vector3(0, 10, 0), inertia, sim.Shapes.Add(sphere), 0.01f));
        for (int i = 0; i < 10; i++)
            sim.Timestep(0.1f);
        var pos = sim.Bodies[handle].Pose.Position;
        Console.WriteLine($"y={pos.Y:F2}");
    }
}
