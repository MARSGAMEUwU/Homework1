using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.DependencyInjection;

[TestClass]
public class ServiceContainerTests
{
    public sealed class Counter
    {
        public static int Created;

        public Counter() => Interlocked.Increment(ref Created);
    }

    public sealed class NeedsGreeter
    {
        public NeedsGreeter(IGreeter greeter) => Greeter = greeter;

        public IGreeter Greeter { get; }
    }

    public sealed class Flexible
    {
        public Flexible()
        {
            Greeter = null;
        }

        public Flexible(IGreeter greeter)
        {
            Greeter = greeter;
        }

        public IGreeter? Greeter { get; }
    }

    public sealed class WithDefault
    {
        public WithDefault(string name = "default") => Name = name;

        public string Name { get; }
    }

    public sealed class Impossible
    {
        public Impossible(IGreeter greeter, Counter counter)
        {
        }
    }

    [TestMethod]
    public void AddSingleton_Instance_IsReturnedEveryTime()
    {
        // Arrange
        var greeter = new Greeter();
        var container = new ServiceContainer().AddSingleton<IGreeter>(greeter);

        // Act
        object? first = container.GetService(typeof(IGreeter));
        object? second = container.GetService(typeof(IGreeter));

        // Assert
        Assert.AreSame(greeter, first);
        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void AddLazySingleton_Factory_IsCalledOnceOnFirstUse()
    {
        // Arrange
        int calls = 0;
        var container = new ServiceContainer().AddLazySingleton<IGreeter>(_ =>
        {
            calls++;
            return new Greeter();
        });

        // Act
        Assert.AreEqual(0, calls, "фабрика не должна вызываться при регистрации");
        object? first = container.GetService(typeof(IGreeter));
        object? second = container.GetService(typeof(IGreeter));

        // Assert
        Assert.AreEqual(1, calls);
        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void AddLazySingleton_ParallelAccess_ReturnsOneInstance()
    {
        // Arrange
        var container = new ServiceContainer().AddLazySingleton<IGreeter>(_ =>
        {
            Thread.Sleep(5);
            return new Greeter();
        });
        var instances = new System.Collections.Concurrent.ConcurrentBag<object?>();

        // Act
        Parallel.For(0, 50, _ => instances.Add(container.GetService(typeof(IGreeter))));

        // Assert
        Assert.AreEqual(1, instances.Distinct().Count());
    }

    [TestMethod]
    public void AddTransient_Factory_CreatesNewInstanceEachTime()
    {
        // Arrange
        var container = new ServiceContainer().AddTransient<IGreeter>(_ => new Greeter());

        // Act
        object? first = container.GetService(typeof(IGreeter));
        object? second = container.GetService(typeof(IGreeter));

        // Assert
        Assert.AreNotSame(first, second);
    }

    [TestMethod]
    public void GetService_Unregistered_ReturnsNull()
    {
        // Act
        object? service = new ServiceContainer().GetService(typeof(IGreeter));

        // Assert
        Assert.IsNull(service);
    }

    [TestMethod]
    public void GetService_ServiceProviderItself_IsAvailable()
    {
        // Arrange
        var container = new ServiceContainer();

        // Act / Assert
        Assert.AreSame(container, container.GetService(typeof(IServiceProvider)));
    }

    [TestMethod]
    public void GetRequiredService_Unregistered_ThrowsInvalidOperationException()
    {
        // Act / Assert
        AssertEx.Throws<InvalidOperationException>(() => new ServiceContainer().GetRequiredService<IGreeter>());
    }

    [TestMethod]
    public void GetRequiredService_Registered_ReturnsTypedService()
    {
        // Arrange
        IServiceProvider container = new ServiceContainer().AddSingleton<IGreeter>(new Greeter());

        // Act
        IGreeter greeter = container.GetRequiredService<IGreeter>();

        // Assert
        Assert.AreEqual("Hello, A", greeter.Greet("A"));
    }

    [TestMethod]
    public void Factory_CanResolveOtherServices()
    {
        // Arrange
        var container = new ServiceContainer()
            .AddSingleton<IGreeter>(new Greeter())
            .AddLazySingleton(sp => new NeedsGreeter(sp.GetRequiredService<IGreeter>()));

        // Act
        NeedsGreeter service = container.GetRequiredService<NeedsGreeter>();

        // Assert
        Assert.IsNotNull(service.Greeter);
    }

    [TestMethod]
    public void AddSingleton_SecondRegistration_ReplacesFirst()
    {
        // Arrange
        var replacement = new Greeter();
        var container = new ServiceContainer()
            .AddSingleton<IGreeter>(new Greeter())
            .AddSingleton<IGreeter>(replacement);

        // Act / Assert
        Assert.AreSame(replacement, container.GetService(typeof(IGreeter)));
    }

    [TestMethod]
    public void Create_ConstructorWithRegisteredDependency_InjectsIt()
    {
        // Arrange
        var factory = new ControllerFactory(new ServiceContainer().AddSingleton<IGreeter>(new Greeter()));

        // Act
        var controller = (NeedsGreeter)factory.Create(typeof(NeedsGreeter));

        // Assert
        Assert.IsNotNull(controller.Greeter);
    }

    [TestMethod]
    public void Create_PrefersConstructorWithMostResolvableParameters()
    {
        // Arrange
        var factory = new ControllerFactory(new ServiceContainer().AddSingleton<IGreeter>(new Greeter()));

        // Act
        var withService = (Flexible)factory.Create(typeof(Flexible));
        var withoutService = (Flexible)new ControllerFactory(new ServiceContainer()).Create(typeof(Flexible));

        // Assert
        Assert.IsNotNull(withService.Greeter);
        Assert.IsNull(withoutService.Greeter);
    }

    [TestMethod]
    public void Create_ParameterWithDefaultValue_UsesDefault()
    {
        // Arrange
        var factory = new ControllerFactory(new ServiceContainer());

        // Act
        var instance = (WithDefault)factory.Create(typeof(WithDefault));

        // Assert
        Assert.AreEqual("default", instance.Name);
    }

    [TestMethod]
    public void Create_UnresolvableDependency_ThrowsInvalidOperationException()
    {
        // Arrange
        var factory = new ControllerFactory(new ServiceContainer().AddSingleton<IGreeter>(new Greeter()));

        // Act
        var ex = AssertEx.Throws<InvalidOperationException>(() => factory.Create(typeof(Impossible)));

        // Assert
        StringAssert.Contains(ex.Message, nameof(Impossible));
    }

    [TestMethod]
    public void Create_EachCall_ReturnsNewInstance()
    {
        // Arrange
        var factory = new ControllerFactory(new ServiceContainer());

        // Act
        object first = factory.Create(typeof(Counter));
        object second = factory.Create(typeof(Counter));

        // Assert
        Assert.AreNotSame(first, second);
    }
}
