using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CTCClaculationInLocalCurrency
{
    public class CTCClaculationInLocalCurrency : IPlugin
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
                if (entity.LogicalName == "new_mehuldatatypestesting")
                {
 
                    try
                    {
                        tracingService.Trace("I am Plugin");


                        Entity updateEntity = new Entity(entity.LogicalName, entity.Id);

                        string CurrencyCod = string.Empty;
                        decimal CTC = 0;
                        decimal ExchangeRate = 0m;
                        string LocalCurrency = GetLocalCurrencyCod(service);
                        tracingService.Trace("Local Currency: " + LocalCurrency);
                        decimal CTCInLocalCurrency = 0;
                        DateTime currentDate = DateTime.Now;

                        var fullEntitys = service.Retrieve(entity.LogicalName, entity.Id, new ColumnSet(
                           "transactioncurrencyid", "new_ctc", "new_exchangerate"
                       ));

                        EntityReference currencyRef = fullEntitys.GetAttributeValue<EntityReference>("transactioncurrencyid");
                        if (currencyRef != null)
                        {

                            Entity currency = service.Retrieve("transactioncurrency", currencyRef.Id,
                                new ColumnSet("isocurrencycode", "currencyname", "currencysymbol", "exchangerate"));

                            CurrencyCod = currency.GetAttributeValue<string>("isocurrencycode");

                            tracingService.Trace("Currency Name: " + CurrencyCod);

                        }

                        Money salaryMoney = fullEntitys.GetAttributeValue<Money>("new_ctc");
                        if (salaryMoney != null)
                        {
                            CTC = salaryMoney.Value;
                            tracingService.Trace("My salary is " + CTC);
                        }

                        if (CTC != 0 && CurrencyCod != null && CurrencyCod != LocalCurrency)
                        {

                            string baseURL = $"https://api.frankfurter.dev/v1/{currentDate:yyyy-MM-dd}?base={CurrencyCod}&symbols={LocalCurrency}";
                            tracingService.Trace("Base URL: " + baseURL);
                            HttpClient client = new HttpClient();

                            HttpResponseMessage res = client.GetAsync(baseURL).Result;

                            Console.WriteLine("Status: " + res.StatusCode);

                            if ((Convert.ToInt32(res.StatusCode)) == 200)
                            {

                                var data = res.Content.ReadAsStringAsync().Result;
                                Console.WriteLine("Response JSON: " + data);

                                JsonDocument doc = JsonDocument.Parse(data);
                                var Rates = doc.RootElement.GetProperty("rates");

                                ExchangeRate = doc.RootElement.GetProperty("rates").GetProperty(LocalCurrency).GetDecimal();
                                tracingService.Trace("Exchange Rate: " + ExchangeRate);

                                CTCInLocalCurrency = ExchangeRate * CTC;
                                tracingService.Trace("CTC in india" + CTCInLocalCurrency);

                                updateEntity["new_exchangerate"] = ExchangeRate;
                                service.Update(updateEntity);

                            }
                            else
                            {
                                tracingService.Trace("Error fetching exchange rate: " + res.StatusCode);

                                throw new InvalidPluginExecutionException("Error fetching exchange rate: " + res.StatusCode);

                            }
                        }
                        else
                        {
                            updateEntity["new_exchangerate"] = 1m;

                            service.Update(updateEntity);
                        }
                    }
                    catch (Exception ex)
                    {
                        tracingService.Trace("FollowUpPlugin: {0}", ex.ToString());
                    }
                }
            }
        }
        public static string GetLocalCurrencyCod(IOrganizationService service) //post-operations
        {
            string fetchXml = $@"<fetch top=""1"">
                <entity name=""organization"">
                    <attribute name=""basecurrencyid"" />
                </entity>
             </fetch>";

            /* Instantiate QueryExpression query
            var query = new QueryExpression("organization");
            query.TopCount = 1;

            // Add columns to query.ColumnSet
            query.ColumnSet.AddColumn("basecurrencyid");
            */

            EntityCollection LocalCurrency = service.RetrieveMultiple(new FetchExpression(fetchXml));
            //EntityCollection LocalCurrency = service.RetrieveMultiple(query);
            Entity localCurrency = new Entity();
            foreach (var DedaultCurrency in LocalCurrency.Entities)
            {

                EntityReference baseCurrencyRef = DedaultCurrency.GetAttributeValue<EntityReference>("basecurrencyid");

                if (baseCurrencyRef != null)
                {
                    // Retrieve the transactioncurrency record
                    localCurrency = service.Retrieve("transactioncurrency", baseCurrencyRef.Id, new ColumnSet("isocurrencycode")
                    );
                }

            }

            return localCurrency.GetAttributeValue<string>("isocurrencycode"); ;
        }
    }
}