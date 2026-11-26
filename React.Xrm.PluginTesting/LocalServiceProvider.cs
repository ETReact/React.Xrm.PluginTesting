using System;
using System.Collections.Generic;
using Microsoft.Xrm.Sdk;

namespace React.Xrm.PluginTesting
{
    /// <summary>
    /// Implements a Constructor that receives the IOrganizationService containing the connection to CRM via Connection String, and a local instance of the ExecutionContext.<br/>
    /// Provides the IExecutionContext and local implementations of ITracingService and IOrganizationServiceFactory to execute the Plugin.<br/>
    /// Initializing a new instance of this class allows to call the "Execute" method of a basic D365 Plugin, using the object as the required parameter "serviceProvider".
    /// </summary>
    public class LocalServiceProvider : IServiceProvider
    {
        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        /// <summary>
        /// Creates a service provider exposing the execution context, a console tracing service and an organization service factory.
        /// </summary>
        /// <param name="service">The organization service used by the plugin (e.g. a CrmServiceClient).</param>
        /// <param name="context">The execution context passed to the plugin.</param>
        public LocalServiceProvider(IOrganizationService service, IPluginExecutionContext context)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (context == null) throw new ArgumentNullException(nameof(context));

            _services[typeof(ITracingService)] = new ConsoleTracingService();
            _services[typeof(IPluginExecutionContext)] = context;
            _services[typeof(IExecutionContext)] = context;
            _services[typeof(IOrganizationServiceFactory)] = new LocalServiceFactory(service);
        }

        /// <summary>
        /// Registers (or replaces) a service, e.g. a custom ITracingService or an IServiceEndpointNotificationService mock.
        /// </summary>
        /// <typeparam name="T">The service type requested by the plugin.</typeparam>
        /// <param name="service">The service implementation.</param>
        /// <returns>The same provider, to allow chaining.</returns>
        public LocalServiceProvider AddService<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            _services[typeof(T)] = service;
            return this;
        }

        /// <inheritdoc/>
        public object GetService(Type serviceType)
            => serviceType != null && _services.TryGetValue(serviceType, out var s) ? s : null;
    }

    /// <summary>
    /// Creates a Local-based Tracing Service to be passed in the serviceProvider parameter of the Execute method: transposes the ITracingService behaviour in a local Console visualization of Plugin Trace Logs.
    /// </summary>
    public class ConsoleTracingService : ITracingService
    {
        /// <inheritdoc/>
        public void Trace(string format, params object[] args)
            => Console.WriteLine(args != null && args.Length > 0 ? string.Format(format, args) : format);
    }

    /// <summary>
    /// Creates a Local-based Service Factory to be passed in the serviceProvider parameter of the Execute method: provides the IOrganizationServiceFactory component.
    /// </summary>
    public class LocalServiceFactory : IOrganizationServiceFactory
    {
        private readonly IOrganizationService _service;

        /// <summary>
        /// Creates a factory that always returns the given organization service.
        /// </summary>
        /// <param name="service">The organization service to return.</param>
        public LocalServiceFactory(IOrganizationService service)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <summary>
        /// Returns the connection's organization service. The <paramref name="userId"/> is ignored: all calls run as the connected user.
        /// </summary>
        public IOrganizationService CreateOrganizationService(Guid? userId) => _service;
    }
}
