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

    public const string Wpf = """
        #nullable disable
        using System;
        using System.Threading.Tasks;
        namespace System.Windows.Threading
        {
            public class Dispatcher
            {
                public void Invoke(Action callback) { }
                public T Invoke<T>(Func<T> callback) => default;
                public object Invoke(Delegate method, params object[] args) => null;
                public Task InvokeAsync(Action callback) => null;
                public Task<T> InvokeAsync<T>(Func<T> callback) => null;
            }
        }
        namespace System.Windows
        {
            public class FrameworkElement { public Threading.Dispatcher Dispatcher => null; }
            public class RoutedEventArgs : EventArgs { }
            public enum Visibility { Visible, Hidden, Collapsed }
        }
        namespace System.Windows.Data { public interface IValueConverter { object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture); } }
        namespace System.Windows.Controls { public class BooleanToVisibilityConverter { } }
        """;

    public const string Settings = "namespace System.Configuration { public class ApplicationSettingsBase { } }";

    public const string LogLibraries = """
        #nullable disable
        namespace log4net { public interface ILog { } public static class LogManager { public static ILog GetLogger(System.Type type) => null; } }
        namespace NLog { public class Logger { } public static class LogManager { public static Logger GetCurrentClassLogger() => null; } }
        """;

    public const string NewSqlClient = "namespace Microsoft.Data.SqlClient { public class SqlConnection { } }";

    public const string EF6 = """
        #nullable disable
        using System.Collections.Generic;
        using System.Linq;
        namespace System.Data.Entity
        {
            public abstract class DbSet<T> : Infrastructure.DbQuery<T> { }
            public class DbContext { public Database Database => null; public int SaveChanges() => 0; }
            public class Database { public IEnumerable<T> SqlQuery<T>(string sql, params object[] args) => null; public int ExecuteSqlCommand(string sql, params object[] args) => 0; }
            public static class QueryableExtensions { public static IQueryable<T> Include<T, P>(this IQueryable<T> q, System.Linq.Expressions.Expression<System.Func<T, P>> path) => q; }
        }
        namespace System.Data.Entity.Infrastructure
        {
            public abstract class DbQuery<T> : IQueryable<T>
            {
                public DbQuery<T> Include(string path) => null;
                public System.Type ElementType => null;
                public System.Linq.Expressions.Expression Expression => null;
                public IQueryProvider Provider => null;
                public IEnumerator<T> GetEnumerator() => null;
                System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => null;
            }
        }
        """;

    public const string EFCore = """
        #nullable disable
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Linq.Expressions;
        using System.Threading;
        using System.Threading.Tasks;
        namespace Microsoft.EntityFrameworkCore
        {
            public abstract class DbSet<T> : IQueryable<T>
            {
                public void Add(T item) { }
                public void Remove(T item) { }
                public Type ElementType => null;
                public Expression Expression => null;
                public IQueryProvider Provider => null;
                public IEnumerator<T> GetEnumerator() => null;
                System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => null;
            }
            public class DbContext : IDisposable
            {
                public DbSet<T> Set<T>() => null;
                public DatabaseFacade Database => null;
                public int SaveChanges() => 0;
                public Task<int> SaveChangesAsync(CancellationToken token = default) => null;
                public void Dispose() { }
            }
            public class DatabaseFacade { }
            public class RawSqlString { public static implicit operator RawSqlString(FormattableString sql) => null; public static implicit operator RawSqlString(string sql) => null; }
            public static class RelationalDatabaseFacadeExtensions
            {
                public static int ExecuteSqlCommand(this DatabaseFacade d, RawSqlString sql, params object[] args) => 0;
                public static int ExecuteSqlCommand(this DatabaseFacade d, FormattableString sql) => 0;
                public static int ExecuteSqlRaw(this DatabaseFacade d, string sql, params object[] args) => 0;
                public static int ExecuteSqlInterpolated(this DatabaseFacade d, FormattableString sql) => 0;
            }
            public interface IIncludableQueryable<T, P> : IQueryable<T> { }
            public static class EntityFrameworkQueryableExtensions
            {
                public static IQueryable<T> Include<T>(this IQueryable<T> q, string path) => q;
                public static IIncludableQueryable<T, P> Include<T, P>(this IQueryable<T> q, Expression<Func<T, P>> path) => null;
                public static IQueryable<T> AsNoTracking<T>(this IQueryable<T> q) => q;
                public static Task<List<T>> ToListAsync<T>(this IQueryable<T> q) => null;
                public static int ExecuteUpdate<T>(this IQueryable<T> q) => 0;
            }
        }
        public class Berth { public Port Port { get; set; } public int Id { get; set; } }
        public class Port { public int Id { get; set; } public string Name { get; set; } public bool IsOpen { get; set; } public List<Berth> Berths { get; set; } public Port Parent { get; set; } }
        public class PortContext : Microsoft.EntityFrameworkCore.DbContext { public Microsoft.EntityFrameworkCore.DbSet<Port> Ports => null; }
        """;

    public const string Owin = "namespace Owin { public interface IAppBuilder { } }";

    public const string Wcf = """
        namespace System.ServiceModel { public class ServiceHost { public ServiceHost(System.Type type) { } } public abstract class ClientBase<T> { } public class ChannelFactory<T> { } }
        """;

    public const string Drawing = "namespace System.Drawing { public class Bitmap { public Bitmap(string file) { } } }";

    public const string EnterpriseLibrary = "namespace Microsoft.Practices.EnterpriseLibrary.Logging { public class LogWriter { } }";

    public const string Serilog = "namespace Serilog { public static class Log { public static void Information(string message) { } public static void CloseAndFlush() { } } }";

    public const string MinimalApi = """
        namespace Microsoft.AspNetCore.Builder
        {
            public static class EndpointRouteBuilderExtensions { public static void MapGroup(string prefix) { } }
            public static class RateLimiterServiceCollectionExtensions { }
        }
        """;

    public const string Swagger = """
        namespace Microsoft.Extensions.DependencyInjection
        {
            public static class SwaggerGenServiceCollectionExtensions { public static void AddSwaggerGen(this IServiceCollection services) { } }
        }
        """;

    public const string MsTest = """
        #nullable disable
        using System;
        using System.Threading.Tasks;
        namespace Microsoft.VisualStudio.TestTools.UnitTesting
        {
            public class TestMethodAttribute : Attribute { }
            public class ExpectedExceptionAttribute : Attribute { public ExpectedExceptionAttribute(Type type) { } public ExpectedExceptionAttribute(Type type, string message) { } }
            public static class Assert
            {
                public static void AreEqual<T>(T expected, T actual) { }
                public static void AreEqual<T>(T expected, T actual, string message) { }
                public static void IsNotNull(object value) { }
                public static void IsTrue(bool value) { }
                public static T ThrowsExactly<T>(Action action) where T : Exception => null;
                public static Task<T> ThrowsExactlyAsync<T>(Func<Task> action) where T : Exception => null;
            }
        }
        """;

    public const string Xunit = """
        #nullable disable
        namespace Xunit
        {
            public class FactAttribute : System.Attribute { }
            public static class Assert { public static void Equal<T>(T expected, T actual) { } public static void NotNull(object value) { } public static void True(bool value) { } }
        }
        """;
}
