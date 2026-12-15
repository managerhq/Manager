using System;
using System.Linq;
using System.Threading.Tasks;
using ManagerServer.Helpers;
using Microsoft.AspNetCore.Http;

namespace ManagerServer.HttpHandlers
{
    [ProtoContract]
    internal sealed class Logout : HttpHandler
    {
        public override async Task Get()
        {
            if (Request.Cookies["session"] != null)
            {
                var cookie = Request.Cookies["session"].ToString();
                if (cookie != null && !string.IsNullOrWhiteSpace(cookie))
                {
                    var userCookie = UserCookie.Deserialize(cookie);
                    if (userCookie != null)
                    {
                        if (userCookie.OnBehalfOf != null)
                        {
                            userCookie.OnBehalfOf = null;
                            Response.Cookies.Append("session", userCookie.Serialize(), new CookieOptions() { Expires = DateTime.UtcNow.AddYears(1), HttpOnly = true, SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax });
                            Response.Redirect(new Users.Users().ToUrl());
                            return;
                        }
                        else
                        {
                            // Revoke the session on the server so a copied cookie stops working too
                            var userRecord = await ApplicationData.Users.GetByUsernameAsync(userCookie.Username);
                            if (userRecord?.Sessions != null && userRecord.Sessions.RemoveAll(x => x.Key == userCookie.UserSession) > 0)
                            {
                                await ApplicationData.Users.Save(userRecord);
                            }

                            userCookie.UserSession = Guid.Empty;
                            Response.Cookies.Append("session", userCookie.Serialize(), new CookieOptions() { Expires = DateTime.UtcNow.AddYears(1), HttpOnly = true, SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax });
                            Response.Redirect("/");
                            return;
                        }
                    }
                }
            }

            Response.Cookies.Delete("session");
            Response.Redirect("/");
        }
    }
}