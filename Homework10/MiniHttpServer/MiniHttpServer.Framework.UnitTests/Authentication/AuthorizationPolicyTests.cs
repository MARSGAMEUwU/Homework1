using System.Reflection;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.Authentication;

[TestClass]
public class AuthorizationPolicyTests
{
    private static MethodInfo M(Type type, string name) => SecuredReflection.Method(type, name);

    // ---------- Наличие / отсутствие [Authorize] ----------

    [TestMethod]
    public void IsRequired_MethodWithoutAttribute_ReturnsFalse()
    {
        Assert.IsFalse(AuthorizationPolicy.IsRequired(typeof(MixedController), M(typeof(MixedController), "Open")));
    }

    [TestMethod]
    public void IsRequired_MethodWithAttribute_ReturnsTrue()
    {
        Assert.IsTrue(AuthorizationPolicy.IsRequired(typeof(MixedController), M(typeof(MixedController), "Secret")));
    }

    [TestMethod]
    public void IsRequired_AttributeOnClass_ProtectsEveryMethod()
    {
        Assert.IsTrue(AuthorizationPolicy.IsRequired(typeof(ClosedController), M(typeof(ClosedController), "Index")));
    }

    [TestMethod]
    public void IsRequired_AttributeOnBaseClass_IsInherited()
    {
        Assert.IsTrue(AuthorizationPolicy.IsRequired(typeof(ClosedDescendant), M(typeof(ClosedController), "Index")));
    }

    [TestMethod]
    public void IsRequired_NullArguments_Throw()
    {
        MethodInfo method = M(typeof(MixedController), "Open");

        AssertEx.Throws<ArgumentNullException>(() => AuthorizationPolicy.IsRequired(null!, method));
        AssertEx.Throws<ArgumentNullException>(() => AuthorizationPolicy.IsRequired(typeof(MixedController), null!));
    }

    // ---------- Доступ ----------

    private static InMemoryHttpRequest RequestWith(string? sessionId)
    {
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("GET", "/mixed/secret");
        if (sessionId != null)
        {
            request.SetRequestCookie(AuthorizationPolicy.SessionCookieName, sessionId);
        }

        return request;
    }

    [TestMethod]
    public void IsAuthorized_OpenMethod_AllowsAnonymous()
    {
        var sessions = new FakeUserSessionService();

        Assert.IsTrue(AuthorizationPolicy.IsAuthorized(RequestWith(null), sessions, typeof(MixedController), M(typeof(MixedController), "Open")));
    }

    [TestMethod]
    public void IsAuthorized_ProtectedMethod_WithoutCookie_Denied()
    {
        var sessions = new FakeUserSessionService();

        Assert.IsFalse(AuthorizationPolicy.IsAuthorized(RequestWith(null), sessions, typeof(MixedController), M(typeof(MixedController), "Secret")));
    }

    [TestMethod]
    public void IsAuthorized_ProtectedMethod_UnknownSession_Denied()
    {
        var sessions = new FakeUserSessionService();

        Assert.IsFalse(AuthorizationPolicy.IsAuthorized(RequestWith("forged"), sessions, typeof(MixedController), M(typeof(MixedController), "Secret")));
    }

    [TestMethod]
    public void IsAuthorized_ProtectedMethod_ValidSession_Allowed()
    {
        var sessions = new FakeUserSessionService();
        string id = sessions.CreateSession(7);

        Assert.IsTrue(AuthorizationPolicy.IsAuthorized(RequestWith(id), sessions, typeof(MixedController), M(typeof(MixedController), "Secret")));
    }

    [TestMethod]
    public void IsAuthorized_ProtectedMethod_ExpiredSession_Denied()
    {
        var sessions = new FakeUserSessionService();
        string id = sessions.CreateSession(7);
        sessions.Expire(id);

        Assert.IsFalse(AuthorizationPolicy.IsAuthorized(RequestWith(id), sessions, typeof(MixedController), M(typeof(MixedController), "Secret")));
    }

    [TestMethod]
    public void GetUserId_ReturnsUserOfSession()
    {
        var sessions = new FakeUserSessionService();
        string id = sessions.CreateSession(42);

        Assert.AreEqual(42, AuthorizationPolicy.GetUserId(RequestWith(id), sessions));
        Assert.IsNull(AuthorizationPolicy.GetUserId(RequestWith(null), sessions));
    }
}
