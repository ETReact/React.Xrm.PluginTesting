using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Tooling.Connector;
using System;

namespace React.Xrm.PluginTesting
{
    /// <summary>
    /// Implements a Create method to initialize a Plugin context based on the SDK step that is going to be tested, and the Primary Entity that acts as the Target of the invocation.<br/>
    /// That allows to simulate the Plugin or the Action exposing the specified Input/Output Parameters.
    /// </summary>
    public static class ExecutionContextFactory
    {
        /// <summary>Pipeline stage number for Pre-validation.</summary>
        public const int PreValidationStage = 10;

        /// <summary>Pipeline stage number for Pre-operation.</summary>
        public const int PreOperationStage = 20;

        /// <summary>Pipeline stage number for Post-operation.</summary>
        public const int PostOperationStage = 40;

        private const string GlobalEntityName = "none";

        /// <summary>
        /// Initialize a Plugin context based on the SDK step that is going to be tested, and the Primary Entity that acts as the Target of the invocation.
        /// </summary>
        /// <param name="actionName">The name of the SDK step that is going to be tested.</param>
        /// <param name="primaryEntityName">The Entity Type that acts as the Target of the invocation. null, empty or "none" for Global Actions.</param>
        /// <param name="primaryEntityId">The Entity Id of the record that acts as the Target of the invocation. Ignored (Guid.Empty) for Global Actions.</param>
        /// <param name="service">The organization service providing the connection to CRM (e.g. a CrmServiceClient).</param>
        /// <param name="isPreOperation">Optional: can simulate a Pre-operation or a Post-operation behaviour. Post-operation by default.</param>
        /// <returns>A synchronous, depth 1 execution context for the calling user.</returns>
        public static RemoteExecutionContext Create(string actionName, string primaryEntityName, Guid primaryEntityId, IOrganizationService service, bool isPreOperation = false)
            => Create(actionName, primaryEntityName, primaryEntityId, service, isPreOperation ? PreOperationStage : PostOperationStage);

        /// <summary>
        /// Initialize a Plugin context for an explicit pipeline stage.
        /// </summary>
        /// <param name="actionName">The name of the SDK step that is going to be tested.</param>
        /// <param name="primaryEntityName">The Entity Type that acts as the Target of the invocation. null, empty or "none" for Global Actions.</param>
        /// <param name="primaryEntityId">The Entity Id of the record that acts as the Target of the invocation. Ignored (Guid.Empty) for Global Actions.</param>
        /// <param name="service">The organization service providing the connection to CRM (e.g. a CrmServiceClient).</param>
        /// <param name="stage">Pipeline stage: 10 (Pre-validation), 20 (Pre-operation) or 40 (Post-operation).</param>
        /// <returns>A synchronous, depth 1 execution context for the calling user.</returns>
        public static RemoteExecutionContext Create(string actionName, string primaryEntityName, Guid primaryEntityId, IOrganizationService service, int stage)
        {
            if (string.IsNullOrWhiteSpace(actionName))
                throw new ArgumentException("The SDK message name is required.", nameof(actionName));
            if (service == null)
                throw new ArgumentNullException(nameof(service));
            if (stage != PreValidationStage && stage != PreOperationStage && stage != PostOperationStage)
                throw new ArgumentOutOfRangeException(nameof(stage), stage, "Stage must be 10 (Pre-validation), 20 (Pre-operation) or 40 (Post-operation).");

            bool isGlobal = string.IsNullOrEmpty(primaryEntityName)
                || string.Equals(primaryEntityName, GlobalEntityName, StringComparison.OrdinalIgnoreCase);

            var whoAmI = (WhoAmIResponse)service.Execute(new WhoAmIRequest());

            return new RemoteExecutionContext
            {
                MessageName = actionName,
                PrimaryEntityName = isGlobal ? GlobalEntityName : primaryEntityName,
                PrimaryEntityId = isGlobal ? Guid.Empty : primaryEntityId,
                Stage = stage,
                CorrelationId = Guid.NewGuid(),
                OperationCreatedOn = DateTime.UtcNow,
                UserId = whoAmI.UserId,
                InitiatingUserId = whoAmI.UserId,
                BusinessUnitId = whoAmI.BusinessUnitId,
                OrganizationId = whoAmI.OrganizationId,
                OrganizationName = (service as CrmServiceClient)?.ConnectedOrgUniqueName,
                // Synchronous Pre/Post-operation steps run inside the database transaction; Pre-validation does not.
                IsInTransaction = stage != PreValidationStage,
                Depth = 1,
                Mode = 0, // sync
            };
        }
    }
}
