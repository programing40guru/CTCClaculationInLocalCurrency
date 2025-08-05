using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Client;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Http;

namespace CTCClaculationInLocalCurrency
{
    public class NewPluginClass : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {

            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));

            // Obtain the execution context from the service provider.
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            // The InputParameters collection contains all the data passed in the message request. 
            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
            {
                // Obtain the target entity from the input parameters.
                Entity entity = (Entity)context.InputParameters["Target"];

                // Obtain the IOrganizationService instance which you will need for web service calls.
                IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);
                if (entity.LogicalName == "new_supportticket")
                {
                    try
                    {
                        tracingService.Trace("I am Other Plugin Class");

                        string TiketSub = entity.GetAttributeValue<string>("new_name");
                        tracingService.Trace("TiketSub: " + TiketSub);

                        RetrieveAttributeRequest retrievePriorityReq = new RetrieveAttributeRequest
                        {
                            EntityLogicalName = "new_supportticket",
                            LogicalName = "new_priority"
                        };


                        RetrieveAttributeResponse Res = (RetrieveAttributeResponse)service.Execute(retrievePriorityReq);

                        PicklistAttributeMetadata OptionSetMetadata = (PicklistAttributeMetadata)Res.AttributeMetadata;
                        bool isOptionSetExit = OptionSetMetadata.OptionSet.Options.Any(o => o.Value == 100000003);
                        tracingService.Trace($"Is Option Set Exist: {isOptionSetExit} ");

                        /* Inset New Option set 
                        InsertOptionValueRequest InsOptionValueReq = new InsertOptionValueRequest
                        {
                            OptionSetName = "new_priority",
                            Label = new Label("Deleted", 1033)
                        };

                        InsertOptionValueResponse response = ((InsertOptionValueResponse)service.Execute(InsOptionValueReq));
                        int NewOptionValue = response.NewOptionValue;

                        tracingService.Trace($"New Option Value Created: {NewOptionValue}"); 
                        */

                        /* update Optionset value
                        UpdateOptionValueRequest UpdateOptionValueReq = new UpdateOptionValueRequest
                        {
                            OptionSetName = "new_priority",
                            Value = 100000003,
                            Label = new Label("Delete", 1033) 
                        };
                        service.Execute(UpdateOptionValueReq);

                        */

                        if (isOptionSetExit == false)
                        {

                            /* Inset New Option set for Local Option set  */
                            InsertOptionValueRequest InsOptionValueReq = new InsertOptionValueRequest
                            {
                                EntityLogicalName = "new_supportticket",
                                AttributeLogicalName = "new_priority",

                                Label = new Label("Depricated", 1033)
                            };

                            InsertOptionValueResponse response = ((InsertOptionValueResponse)service.Execute(InsOptionValueReq));
                            int NewOptionValue = response.NewOptionValue;


                            var publishRequest = new PublishXmlRequest
                            {
                                ParameterXml = $"<importexportxml><entities><entity>new_supportticket</entity></entities></importexportxml>"
                            };

                            service.Execute(publishRequest);

                            tracingService.Trace($"New Option Value Created: {NewOptionValue}");
                        }
                        else
                        {
                            /* Delete Option set value */

                            int[] DelatingValues = { 100000003 };
                            foreach (int value in DelatingValues)
                            {
                                DeleteOptionValueRequest deleteOptionValueRequest = new DeleteOptionValueRequest
                                {
                                    // OptionSetName = "new_priority",
                                    EntityLogicalName = "new_supportticket",   // Local OptionSet entity
                                    AttributeLogicalName = "new_priority",     // Local OptionSet field
                                    Value = value
                                };
                                service.Execute(deleteOptionValueRequest);

                                var publishRequests = new PublishXmlRequest
                                {
                                    //below is for global option set
                                    //  ParameterXml = $"<importexportxml><optionsets><optionset>new_priority</optionset></optionsets></importexportxml>"

                                    ParameterXml = $"<importexportxml><entities><entity>new_supportticket</entity></entities></importexportxml>"
                                };

                                service.Execute(publishRequests);
                            }

                        }
                        SendReqForRunWorkflow(service, tracingService);

                        tracingService.Trace("try CaseFinished");
                    }
                    catch (Exception ex)
                    {
                        tracingService.Trace("FollowUpPlugin: {0}", ex.ToString());
                    }
                }
            }
        }
        public static void SendReqForRunWorkflow(IOrganizationService service, ITracingService tracingService)
        {
            string flowTriggerUrl = "https://e4da57c55fd0e28a8246bb5c3fae5f.d1.environment.api.powerplatform.com:443/powerautomate/automations/direct/workflows/ff12bfec6b744154ae6d53e050a0b6d8/triggers/manual/paths/invoke/?api-version=1&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=_ymW0y9D63MBD3wS0sbarWciEeNSWdYg-GGZeJWAyVQ";
            try
            {
                HttpClient client = new HttpClient();

                string json = "{\"message\":\"I am Mehul\"}";
                var Content = new StringContent(json, Encoding.UTF8, "application/json");
                 
                HttpResponseMessage Response = client.PostAsync(flowTriggerUrl, Content).Result;

                tracingService.Trace("Response Status Code: " + Response.StatusCode);

                if (Response.IsSuccessStatusCode)
                {
                    string responseContent = Response.Content.ReadAsStringAsync().Result;
                    tracingService.Trace("Response from Power Automate: " + responseContent);
                }
                else
                {
                    tracingService.Trace("Error calling Power Automate: " + Response.ReasonPhrase);
                }
            }
            catch (Exception ex)
            {
                tracingService.Trace("FollowUpPlugin: {0}", ex.ToString());
            }

        }
    }
}
