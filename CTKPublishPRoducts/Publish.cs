using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;

namespace CTKPublishProductsBulk
{
    public class BulkPublish
    {
        public static void Run(IOrganizationService service)
        {
            int pageNumber = 1;
            string pagingCookie = null;
            int fetchCount = 5000;

            do
            {
                QueryExpression query = new QueryExpression("product")
                {
                    ColumnSet = new ColumnSet("productid"),
                    PageInfo = new PagingInfo()
                    {
                        PageNumber = pageNumber,
                        Count = fetchCount,
                        PagingCookie = pagingCookie
                    },
                    Criteria =
                    {
                        Conditions =
                        {
                            new ConditionExpression("statecode", ConditionOperator.Equal, 2) // Draft
                        }
                    }
                };

                EntityCollection results = service.RetrieveMultiple(query);

                if (results.Entities.Count == 0)
                    break;

                Console.WriteLine($"Processing page {pageNumber} - Records: {results.Entities.Count}");

                ExecuteMultipleRequest batchRequest = new ExecuteMultipleRequest()
                {
                    Settings = new ExecuteMultipleSettings()
                    {
                        ContinueOnError = true,
                        ReturnResponses = false
                    },
                    Requests = new OrganizationRequestCollection()
                };

                foreach (var product in results.Entities)
                {
                    UpdateRequest updateRequest = new UpdateRequest
                    {
                        Target = new Entity("product", product.Id)
                        {
                            ["statecode"] = new OptionSetValue(0), // Active
                            ["statuscode"] = new OptionSetValue(1)
                        }
                    };

                    batchRequest.Requests.Add(updateRequest);

                    // Execute batch every 1000 records
                    if (batchRequest.Requests.Count == 1000)
                    {
                        service.Execute(batchRequest);
                        batchRequest.Requests.Clear();
                    }
                }

                // Execute remaining
                if (batchRequest.Requests.Count > 0)
                {
                    service.Execute(batchRequest);
                }

                pagingCookie = results.PagingCookie;
                pageNumber++;

            } while (true);

            Console.WriteLine("Publishing completed.");
        }
    }
}