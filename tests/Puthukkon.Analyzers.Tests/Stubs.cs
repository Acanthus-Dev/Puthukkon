namespace Puthukkon.Analyzers.Tests;

/// <summary>Minimal declarations of libraries the rules look for. Rules match by metadata name, so these replace the real packages.</summary>
public static class Stubs
{
    /// <summary>Compiles the sample together with library declarations.</summary>
    public static TestOptions With(params string[] libraries) => new() { Extra = libraries };

    public const string SystemWeb = """
        #nullable disable
        namespace System.Web.Caching { public class Cache { public object this[string key] { get => null; set { } } } }
        namespace System.Web
        {
            public class HttpContextBase { public Caching.Cache Cache => null; }
            public class HttpContext { public static HttpContext Current => null; public Caching.Cache Cache => null; public SessionState.HttpSessionState Session => null; public HttpServerUtility Server => null; public string User => null; }
            public class HttpRuntime { public static Caching.Cache Cache => null; }
            public class HttpServerUtility { public string MapPath(string path) => path; }
            public class HttpApplication { }
        }
        namespace System.Web.SessionState { public class HttpSessionState { public object this[string key] { get => null; set { } } } }
        namespace System.Web.Hosting
        {
            public static class HostingEnvironment
            {
                public static string MapPath(string path) => path;
                public static void QueueBackgroundWorkItem(System.Action<System.Threading.CancellationToken> work) { }
            }
        }
        namespace System.Web.Script.Serialization { public class JavaScriptSerializer { public string Serialize(object o) => ""; public T Deserialize<T>(string s) => default; } }
        """;

    public const string WebApi = """
        #nullable disable
        using System.Net;
        using System.Net.Http;
        namespace System.Web.Http
        {
            public interface IHttpActionResult { }
            public class ApiController
            {
                public HttpRequestMessage Request => null;
                protected internal IHttpActionResult Ok() => null;
                protected internal IHttpActionResult Ok<T>(T value) => null;
                protected internal IHttpActionResult NotFound() => null;
                protected internal IHttpActionResult BadRequest() => null;
            }
            public class RoutePrefixAttribute : System.Attribute { public RoutePrefixAttribute(string prefix) { } }
        }
        namespace System.Net.Http
        {
            public static class HttpRequestMessageExtensions
            {
                public static HttpResponseMessage CreateResponse(this HttpRequestMessage request, HttpStatusCode statusCode) => null;
                public static HttpResponseMessage CreateResponse<T>(this HttpRequestMessage request, HttpStatusCode statusCode, T value) => null;
            }
        }
        """;

    public const string AspNetCore = """
        #nullable disable
        namespace Microsoft.AspNetCore.Mvc
        {
            public interface IActionResult { }
            public class ActionResult : IActionResult { }
            public class ActionResult<T> { public static implicit operator ActionResult<T>(T value) => null; public static implicit operator ActionResult<T>(ActionResult value) => null; }
            public class ApiControllerAttribute : System.Attribute { }
            public class RouteAttribute : System.Attribute { public RouteAttribute(string template) { } }
            public class HttpGetAttribute : System.Attribute { public HttpGetAttribute(string template = "") { } }
            public class ControllerBase
            {
                public ModelBinding.ModelStateDictionary ModelState => null;
                public ActionResult Ok(object value = null) => null;
                public ActionResult NotFound() => null;
                public ActionResult BadRequest(object value = null) => null;
                public ActionResult StatusCode(int code) => null;
                public Microsoft.AspNetCore.Http.HttpResponse Response => null;
            }
            public class Controller : ControllerBase { }
        }
        namespace Microsoft.AspNetCore.Mvc.ModelBinding { public class ModelStateDictionary { public bool IsValid => true; } }
        namespace Microsoft.AspNetCore.Mvc.Filters { public interface IFilterMetadata { } }
        namespace Microsoft.AspNetCore.Http
        {
            public interface IMiddleware { }
            public interface IHeaderDictionary { void Append(string key, string value); string this[string key] { get; set; } }
            public static class HeaderDictionaryExtensions { public static void Add(this IHeaderDictionary headers, string key, string value) { } }
            public class HttpResponse { public IHeaderDictionary Headers => null; public int StatusCode { get; set; } }
            public class HttpContext { public HttpResponse Response => null; }
        }
        namespace Microsoft.AspNetCore.Diagnostics { public interface IExceptionHandler { } }
        """;

    public const string Jwt = """
        #nullable disable
        namespace System.IdentityModel.Tokens.Jwt { public class JwtSecurityTokenHandler { public object ValidateToken(string token) => null; } }
        """;

    public const string Containers = """
        #nullable disable
        namespace Unity
        {
            public interface IUnityContainer { object Resolve(System.Type type); }
            public class UnityContainer : IUnityContainer { public object Resolve(System.Type type) => null; }
            public static class UnityContainerExtensions { public static T Resolve<T>(this IUnityContainer container) => default; }
        }
        namespace Autofac
        {
            public class ContainerBuilder { }
            public static class RegistrationExtensions { public static void RegisterType<T>(this ContainerBuilder b) { } public static void RegisterModule<T>(this ContainerBuilder b) { } }
        }
        namespace Ninject { public class StandardKernel { } }
        namespace Ninject.Modules { public abstract class NinjectModule { public abstract void Load(); } }
        """;

    public const string Caching = """
        #nullable disable
        namespace System.Runtime.Caching { public class MemoryCache { public MemoryCache(string name) { } public static MemoryCache Default => null; public object Get(string key) => null; } }
        namespace Microsoft.Extensions.Caching.Memory
        {
            public interface IMemoryCache { bool TryGetValue(object key, out object value); }
            public static class CacheExtensions
            {
                public static bool TryGetValue<T>(this IMemoryCache cache, object key, out T value) { value = default; return false; }
                public static T Set<T>(this IMemoryCache cache, object key, T value) => value;
            }
        }
        namespace Microsoft.Extensions.Caching.Distributed { public interface IDistributedCache { byte[] Get(string key); void Set(string key, byte[] value); } }
        """;

    public const string Redis = """
        #nullable disable
        using System.Threading.Tasks;
        namespace StackExchange.Redis
        {
            public enum CommandFlags { None }
            public interface IDatabaseAsync { Task<string> StringGetAsync(string key, CommandFlags flags = CommandFlags.None); Task<bool> KeyDeleteAsync(string key); }
            public interface IDatabase : IDatabaseAsync { string StringGet(string key, CommandFlags flags = CommandFlags.None); bool KeyDelete(string key); long Local(); }
            public interface IConnectionMultiplexer : System.IDisposable { IDatabase GetDatabase(); }
            public class ConnectionMultiplexer : IConnectionMultiplexer
            {
                public static ConnectionMultiplexer Connect(string configuration) => null;
                public IDatabase GetDatabase() => null;
                public void Dispose() { }
            }
        }
        """;

    public const string Azure = """
        namespace Azure.Identity { public class ClientSecretCredential { public ClientSecretCredential(string tenant, string client, string secret) { } } public class DefaultAzureCredential { } }
        """;

    public const string Hosting = "namespace Microsoft.Extensions.Hosting { public abstract class BackgroundService { } }";
}
