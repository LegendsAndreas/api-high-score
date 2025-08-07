using System;
using System.Collections.Specialized;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace ApiHighScore
{
    class Program
    {
        private const string JsonUrl = "C:\\Users\\andre\\Desktop\\Pog grammering\\C#\\ApiHighScore\\ApiHighScore\\scores.json";
        static async Task Main(string[] args)
        {
            var api = new Api();
            await api.StartListenerAsync();
        }

        public class Api
        {
            private HttpListener listener;

            public async Task StartListenerAsync()
            {
                listener = new HttpListener();

                listener.Prefixes.Add("http://localhost:8080/");
                listener.Start();
                Console.WriteLine("Listening for incoming connections on http://localhost:8080/");

                while (true)
                {
                    HttpListenerContext context = await listener.GetContextAsync();
                    HttpListenerRequest request = context.Request;

                    switch (request.HttpMethod)
                    {
                        case "GET":
                            Console.WriteLine("Received a GET request");
                            Task.Run(() => HandleGet(context));
                            break;
                        case "POST":
                            Console.WriteLine("Received a POST request");
                            Task.Run(() => HandlePost(context));
                            break;
                        case "PUT":
                            Console.WriteLine("Received a PUT request");
                            Task.Run(() => HandlePut(context));
                            break;
                        case "DELETE":
                            Console.WriteLine("Received a DELETE request");
                            Task.Run(() => HandleDelete(context));
                            break;
                        case "OPTIONS":
                            Console.WriteLine("Received an OPTIONS request");
                            // After we do this, a magical second request will come, which will be a PUT request.
                            AddCorsHeaders(context.Response);
                            context.Response.StatusCode = 200;
                            context.Response.Close();
                            break;
                        default:
                            Console.WriteLine("Invalid request");
                            Console.WriteLine("Request method: " + request.HttpMethod);
                            await SendMessage(context, "Invalid request", HttpStatusCode.BadRequest);
                            break;
                    }
                }
            }

            private async Task HandleGet(HttpListenerContext context)
            {
                string? contextUrlPath = context.Request.Url?.AbsolutePath;
                Console.WriteLine("Received a GET request for " + contextUrlPath);

                if (contextUrlPath == null)
                {
                    Console.WriteLine("No path found in request");
                    await SendMessage(
                        context,
                        "No path found in request",
                        HttpStatusCode.BadRequest
                    );
                    return;
                }

                if (contextUrlPath == "/")
                {
                    try
                    {
                        var response = context.Response;
                        AddCorsHeaders(response);
                        string responseString = await File.ReadAllTextAsync(
                            "./scores.json");
                        byte[] buffer = System.Text.Encoding.UTF8.GetBytes(responseString);
                        int buffLen = buffer.Length;
                        response.ContentLength64 = buffLen;
                        await response.OutputStream.WriteAsync(buffer, 0, buffLen);
                        response.OutputStream.Close();
                    }
                    catch (FileNotFoundException ex)
                    {
                        Console.WriteLine("File not found exception caught during GET, '/': " + ex.Message);
                        await SendMessage(
                            context,
                            "File not found exception caught during GET, '/': " + ex.Message,
                            HttpStatusCode.NotFound
                        );
                        return;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Generel exception caught during GET, '/': " + ex.Message);
                        await SendMessage(
                            context,
                            "Generel exception caught during GET, '/':  " + ex.Message,
                            HttpStatusCode.InternalServerError
                        );
                        return;
                    }
                }

                List<string> urlSegments = contextUrlPath.Split('/').ToList();
                foreach (string segment in urlSegments)
                {
                    Console.WriteLine("Segment: " + segment);
                    if (segment == "high-score" && urlSegments.Count == 2)
                    {
                        try
                        {
                            string json = File.ReadAllText(JsonUrl);

                            var jsonObj = System.Text.Json.JsonDocument.Parse(json);
                            if (jsonObj.RootElement.TryGetProperty("high-score", out var highScoreElement))
                            {
                                int highScore = highScoreElement.GetInt32();

                                string responseJson = $"{{\"high-score\": {highScore} }}";
                                byte[] buffer = System.Text.Encoding.UTF8.GetBytes(responseJson);
                                context.Response.ContentType = "application/json";
                                AddCorsHeaders(context.Response);
                                await context.Response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                                context.Response.OutputStream.Close();
                            }
                            else
                            {
                                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                                AddCorsHeaders(context.Response);
                                await context.Response.OutputStream.WriteAsync(
                                    System.Text.Encoding.UTF8.GetBytes("{\"error\": \"high-score not found\"}"));
                                context.Response.OutputStream.Close();
                            }
                        }
                        catch (JsonException ex)
                        {
                            Console.WriteLine("Json exception caught during GET, '/high-score': " + ex.Message);
                            await SendMessage(
                                context,
                                "Json exception caught during GET, '/high-score': " + ex.Message,
                                HttpStatusCode.BadRequest
                            );
                            return;
                        }
                        catch (FileNotFoundException ex)
                        {
                            Console.WriteLine(
                                "File not found exception caught during GET, '/high-score': " + ex.Message);
                            await SendMessage(
                                context,
                                "File not found exception caught during GET, '/high-score': " + ex.Message,
                                HttpStatusCode.NotFound
                            );
                            return;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Exception caught during GET, '/high-score': " + ex.Message);
                            await SendMessage(
                                context,
                                "Exception caught during GET, '/high-score': " + ex.Message,
                                HttpStatusCode.InternalServerError
                            );
                            return;
                        }
                    }
                }
            }

            private void HandlePost(HttpListenerContext context)
            {
                string? contextUrl = context.Request.Url?.AbsolutePath;
            }

            private async Task HandlePut(HttpListenerContext context)
            {
                string? contextUrl = context.Request.Url?.AbsolutePath;
                Console.WriteLine($"PUT request for path: {contextUrl}");

                if (contextUrl == null)
                {
                    Console.WriteLine("No path found in request");
                    await SendMessage(
                        context,
                        "No path found in request",
                        HttpStatusCode.BadRequest
                    );
                    return;
                }

                if (contextUrl == "/")
                {
                    Console.WriteLine("Invalid path in request");
                    await SendMessage(
                        context,
                        "You need to provide an argument for what to update",
                        HttpStatusCode.BadRequest
                    );
                    return;
                }

                List<string> urlSegments = contextUrl.Split('/').ToList();
                try
                {
                    foreach (string segment in urlSegments)
                    {
                        if (segment == "high-score")
                        {
                            Console.WriteLine("Updating high-score");
                            string? newHighScore = context.Request.QueryString["high-score-value"];
                            Console.WriteLine($"Query string: {context.Request.Url?.Query}");
                            Console.WriteLine($"High score value: {newHighScore}");

                            if (string.IsNullOrEmpty(newHighScore))
                            {
                                await SendMessage(
                                    context,
                                    "No high-score value provided",
                                    HttpStatusCode.BadRequest
                                );
                                return;
                            }

                            int scoreNum;
                            bool success = int.TryParse(newHighScore, out scoreNum);
                            if (!success)
                            {
                                await SendMessage(
                                    context,
                                    $"Invalid high-score value provided '{newHighScore}'",
                                    HttpStatusCode.BadRequest
                                );
                                return;
                            }

                            await SetHighScore(scoreNum);
                            await SendMessage(context, "High-score has been updated", HttpStatusCode.OK);
                        }
                    }
                }
                catch (FileNotFoundException ex)
                {
                    Console.WriteLine("File not found exception caught during PUT " + ex);
                    await SendMessage(
                        context,
                        "File not found exception caught during PUT " + ex,
                        HttpStatusCode.NotFound
                    );
                    return;
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Exception caught during PUT " + ex);
                    await SendMessage(
                        context,
                        "Exception caught during PUT " + ex,
                        HttpStatusCode.InternalServerError
                    );
                    return;
                }
            }

            private async Task HandleDelete(HttpListenerContext context)
            {
            }

            /// Sends a message and closes the connection of the given context
            private async Task SendMessage(HttpListenerContext context, string msg, HttpStatusCode code)
            {
                var response = context.Response;
                context.Response.StatusCode = (int)code;
                AddCorsHeaders(response);
                byte[] buffer = System.Text.Encoding.UTF8.GetBytes(msg);
                int buffLen = buffer.Length;
                response.ContentLength64 = buffLen;
                await response.OutputStream.WriteAsync(buffer, 0, buffLen);
                response.OutputStream.Close();
            }

            private async Task<JsonNode> GetJsonNodeAsync()
            {
                string file = await File.ReadAllTextAsync(
                    JsonUrl);
                return JsonNode.Parse(file)!;
            }

            private async Task SetHighScore(int score)
            {
                JsonNode json = await GetJsonNodeAsync();
                json["high-score"] = score;

                await File.WriteAllTextAsync(
                    JsonUrl,
                    json.ToJsonString(new JsonSerializerOptions
                    {
                        WriteIndented = true
                    })
                );
            }

            public void AddCorsHeaders(HttpListenerResponse response)
            {
                response.AddHeader("Access-Control-Allow-Origin", "http://localhost:5025");
                response.AddHeader("Access-Control-Allow-Methods", "*");
                response.AddHeader("Access-Control-Allow-Headers", "*");
                response.AddHeader("Access-Control-Expose-Headers", "Content-Disposition");
            }
        }
    }
}