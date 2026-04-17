using NUnit.Framework;
using System;
using System.Net;
using System.Text.Json;
using RestSharp;
using RestSharp.Authenticators;
using System.Globalization;
using ExamPrepIdeaCenter.Models;
using System.Linq;



namespace ExamPrepIdeaCenter
{
    [TestFixture]
    public class Tests
    {
        private RestClient client;

        private static string lastCreatedIdeaId;
        private const string BaseUrl = "http://144.91.123.158:82";
        private const string StaticToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJKd3RTZXJ2aWNlQWNjZXNzVG9rZW4iLCJqdGkiOiJhN2ZhMTM3MS04NzI0LTQ3ZDktOTBmYS0wYzMzOTE3Zjc5MjQiLCJpYXQiOiIwNC8xNi8yMDI2IDIyOjI4OjU4IiwiVXNlcklkIjoiNjBhNDUwZjUtZDNjYy00M2M0LTUzYmQtMDhkZTc2YTJkM2VjIiwiRW1haWwiOiJUZXN0RXhhbTFAdGVzdC5jb20iLCJVc2VyTmFtZSI6IlRlc3RFeGFtMSIsImV4cCI6MTc3NjQwMDEzOCwiaXNzIjoiSWRlYUNlbnRlcl9BcHBfU29mdFVuaSIsImF1ZCI6IklkZWFDZW50ZXJfV2ViQVBJX1NvZnRVbmkifQ.mgmUla3SSfSk0XKMPfoeAKUFmF88Uwry2RPTlI36izs";
        private const string LoginEmail = "TestExam1@test.com";
        private const string LognPassword = "Test123";

        [OneTimeSetUp]
        public void Setup()
        {
            string jwtToken;
            if (!string.IsNullOrWhiteSpace(StaticToken))
            {
                jwtToken = StaticToken;
            }
            else
            {
                jwtToken = GetJwtToken(LoginEmail, LognPassword);
            }

            var options = new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(jwtToken)
            };

            this.client = new RestClient(options);

        }

        private string GetJwtToken(string email, string password)
        {
            var tempClient = new RestClient(BaseUrl);
            var request = new RestRequest("/api/User/Authentication", Method.Post);
            request.AddJsonBody(new { email, password });
            var response = tempClient.Execute(request);

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var content = JsonSerializer.Deserialize<JsonElement>(response.Content);
                var token = content.GetProperty("token").GetString();

                if (string.IsNullOrWhiteSpace(token))
                {
                    throw new InvalidOperationException("Token is null or empty.");
                }
                return token;
            }
            else
            {
                throw new InvalidOperationException($"Failed to authenticate. Status Code: {response.StatusCode}, Response: {response.Content}");
            }


        }

        [Order(1)]
        [Test]
        public void CreateIdea_WithRequiredFields_ShouldRetrunSuccesss()
        {
            //Arrange
            var ideaData = new IdeaDTO
            {
                Title = "Test Idea",
                Description = "This is a test idea description.",
                Url = ""
            };
            var request = new RestRequest("/api/Idea/Create", Method.Post);
            request.AddJsonBody(ideaData);

            //Act
            var response = this.client.Execute(request);

            //Assert
            var createResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Expected status code 200 OK");
            Assert.That(createResponse.Msg, Is.EqualTo("Successfully created!"));

        }

        [Order(2)]
        [Test]
        public void GetAllIdeas_ShouldReturnSuccess()
        {
            //Arrange
            var request = new RestRequest("/api/Idea/All", Method.Get);

            //Act
            var response = this.client.Execute(request);


            //Assert
            var responseItems = JsonSerializer.Deserialize<List<ApiResponseDTO>>(response.Content);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(responseItems, Is.Not.Empty);
            Assert.That(responseItems, Is.Not.Null);

            lastCreatedIdeaId = responseItems.LastOrDefault()?.Id;

        }

        [Order(3)]
        [Test]
        public void EditExistingIdea_ShouldReturnSuccess()
        {
            //Arrange

            var editRequestData = new IdeaDTO
            {
                Title = "Updated Test Idea",
                Description = "This is an updated test idea description.",
                Url = ""
            };

            var request = new RestRequest("/api/Idea/Edit", Method.Put);
            request.AddQueryParameter("ideaId", lastCreatedIdeaId);
            request.AddJsonBody(editRequestData);

            //Act
            var response = this.client.Execute(request);
            var editResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);



            //Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Expected status code 200 OK");
            Assert.That(editResponse.Msg, Is.EqualTo("Edited successfully"));
        }


        [Order(4)]
        [Test]
        public void DeleteExistingIdea_ShouldReturnSuccess()
        {
            //Arrange
            var request = new RestRequest("/api/Idea/Delete", Method.Delete);
            request.AddQueryParameter("ideaId", lastCreatedIdeaId);

            //Act
            var response = this.client.Execute(request);
        

            //Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Expected status code 200 OK");
            Assert.That(response.Content, Is.EqualTo("\"The idea is deleted!\""));

        }


        [Order(5)]
        [Test]
        public void CreateIdea_WithMissingRequiredFields_ShouldReturnBadRequest()
        {
            //Arrange
            var ideaData = new IdeaDTO
            {
                Title = "",
                Description = "",
                Url = ""
            };
            var request = new RestRequest("/api/Idea/Create", Method.Post);
            request.AddJsonBody(ideaData);
            //Act
            var response = this.client.Execute(request);
            //Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "Expected status code 400 Bad Request");
        }

        [Order(6)]
        [Test]
        public void EditNonExistingIdea_ShouldReturnBadRequest()
        {
            //Arrange
            string noneExistingIdeaId = "9999999";
            var editRequestData = new IdeaDTO
            {
                Title = "Updated Test Idea",
                Description = "This is an updated test idea description.",
                Url = ""
            };
            var request = new RestRequest("/api/Idea/Edit", Method.Put);
            request.AddQueryParameter("ideaId", noneExistingIdeaId);
            request.AddJsonBody(editRequestData);
            //Act
            var response = this.client.Execute(request);
            //Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "Expected status code 400 Bad Request");
        }


        [Order(7)]
        [Test]

        public void DeleteNonExistingIdea_ShouldReturnBadRequest()
        {
            //Arrange
            string noneExistingIdeaId = "9999999";
            var request = new RestRequest("/api/Idea/Delete", Method.Delete);
            request.AddQueryParameter("ideaId", noneExistingIdeaId);
            //Act
            var response = this.client.Execute(request);
            //Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "Expected status code 400 Bad Request");
            Assert.That(response.Content, Is.EqualTo("\"There is no such idea!\""));
        }

        [OneTimeTearDown]
            public void TearDown()
            {
                this.client.Dispose();
            }
        }
    }
