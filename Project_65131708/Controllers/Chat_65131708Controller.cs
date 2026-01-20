using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;
using Newtonsoft.Json;
using Project_65131708.Models;
using Project_65131708.Services;
using System.Data.SqlClient;
using System.Configuration;
using System.Data.Entity;
using System.Threading.Tasks;

namespace Project_65131708.Attributes
{
    public class Chat_65131708Controller : Controller
    {
        private readonly QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();

        private long? CurrentUserId
        {
            get
            {
                if (Session["UserID"] == null) return null;
                if (long.TryParse(Session["UserID"].ToString(), out long uid)) return uid;
                return null;
            }
        }

        private string CurrentUserRole
        {
            get
            {
                return Session["UserRole"] as string;
            }
        }

        [HttpGet]
        public ActionResult Inbox()
        {
            var role = CurrentUserRole;
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase) && 
                !string.Equals(role, "Quản lý", StringComparison.OrdinalIgnoreCase))
            {
                // Fix: Redirect to Login if not authorized, or Admin Home if session weirdness
                 if (Session["UserID"] != null)
                 {
                    // Logged in but not Admin/Poster? Maybe redirect to User home
                    return RedirectToAction("Index", "Home", new { area = "" });
                 }
                 return RedirectToAction("LoginAdmin", "TaiKhoan_65131708", new { area = "" });
            }

            ViewBag.IsPoster = string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase);
            return View();
        }

        [HttpGet]
        public JsonResult GetMyConversationId()
        {
            var uid = CurrentUserId;
            if (uid == null)
            {
                return Json(new { success = false, redirectLogin = true }, JsonRequestBehavior.AllowGet);
            }

            long conversationId = GetOrCreateConversationForUser(uid.Value);
            return Json(new { success = true, conversationId = conversationId }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult Poll(long conversationId, long sinceId = 0)
        {
            try
            {
                var uid = CurrentUserId;
                if (uid == null)
                {
                    return Json(new { success = false, redirectLogin = true }, JsonRequestBehavior.AllowGet);
                }

                if (!CanAccessConversation(conversationId, uid.Value, CurrentUserRole))
                {
                    return Json(new { success = false, message = "Không có quyền." }, JsonRequestBehavior.AllowGet);
                }

                // EF: Get messages
                var messages = db.ChatMessages
                    .Where(m => m.ConversationId == conversationId && m.MessageId > sinceId)
                    .OrderBy(m => m.MessageId)
                    .ToList()
                    .Select(m =>
                    {
                        ChatPayload_65131708 payload = null;
                        if (!string.IsNullOrWhiteSpace(m.PayloadJson))
                        {
                            try { payload = JsonConvert.DeserializeObject<ChatPayload_65131708>(m.PayloadJson); }
                            catch { /* Ignore bad JSON */ }
                        }

                        return new ChatMessageDto_65131708
                        {
                            Id = m.MessageId,
                            UserId = m.UserId,
                            SenderRole = m.SenderRole,
                            CreatedAt = m.CreatedAt,
                            Payload = payload
                        };
                    })
                    .ToList();

                return Json(new { success = true, messages = messages }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                // Prevent 500 Error Popup
                return Json(new { success = false, message = "Lỗi Poll: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> SendUserMessage(string text, HttpPostedFileBase image)
        {
            try
            {
                var uid = CurrentUserId;
                if (uid == null)
                {
                    return Json(new { success = false, redirectLogin = true });
                }

                long conversationId = GetOrCreateConversationForUser(uid.Value);

                string imageUrl = null;
                byte[] imageBytes = null;
                string imageMimeType = null;
                if (image != null && image.ContentLength > 0)
                {
                    imageMimeType = image.ContentType;
                    using (var ms = new MemoryStream())
                    {
                        if (image.InputStream.CanSeek) image.InputStream.Position = 0;
                        image.InputStream.CopyTo(ms);
                        imageBytes = ms.ToArray();
                        if (image.InputStream.CanSeek) image.InputStream.Position = 0;
                    }

                    imageUrl = SaveChatImage(image);
                    if (imageUrl == null)
                    {
                        return Json(new { success = false, message = "Ảnh không hợp lệ." });
                    }
                }

                var payload = new ChatPayload_65131708
                {
                    Text = string.IsNullOrWhiteSpace(text) ? null : text.Trim(),
                    ImageUrl = imageUrl
                };

                // 1. Save User Message
                long msgId = InsertMessage(conversationId, uid.Value, "User", payload);
                UpdateConversationTimestamps(conversationId, lastUserMessageAt: DateTime.Now);

                // 2. AI ENHANCEMENT: Extract context from user text
                if (!string.IsNullOrWhiteSpace(payload.Text))
                {
                    try
                    {
                        var contextService = new DVBgHT(db);
                        var context = contextService.TrichXuatBgHT(payload.Text);

                        // Only save if meaningful context is extracted
                        if (context.SoNguoi.HasValue || context.CoTreEm ||
                            (context.TinhTrangSK != null && context.TinhTrangSK.Length > 0) ||
                            !string.IsNullOrEmpty(context.CheDo) ||
                            context.KhoangGia.HasValue ||
                            !string.IsNullOrEmpty(context.TamTrang))
                        {
                            contextService.LuuBgHT(conversationId, context);
                        }
                    }
                    catch (Exception ctxEx)
                    {
                        // Log but don't fail the request
                        System.Diagnostics.Debug.WriteLine($"Context extraction error: {ctxEx.Message}");
                    }
                }

                // 3. Check if human has responded
                bool hasHumanResponded = db.ChatConversations
                    .Where(c => c.ConversationId == conversationId)
                    .Select(c => c.HasHumanResponded)
                    .FirstOrDefault();

                string currentRole = CurrentUserRole;

                // 4. AI AUTO-REPLY LOGIC
                if ((string.IsNullOrEmpty(currentRole) || currentRole == "User" || currentRole == "KhachHang") && !hasHumanResponded)
                {
                    // Call async AI method correctly with await
                    var botReply = await BuildBotReplyAsync(payload.Text, conversationId, imageBytes, imageMimeType);

                    // --- FIX FOR FOREIGN KEY ERROR ---
                    // Find a valid UserID for the bot (don't use 0)
                    long botUserId = db.Users
                                     .Where(u => u.Username == "chatbot" || u.Username == "admin" || u.RoleID == 1)
                                     .Select(u => u.UserID)
                                     .OrderBy(id => id)
                                     .FirstOrDefault();

                    // Fallback if no user found (this assumes ID 1 exists, otherwise creating a user is safer)
                    if (botUserId == 0) botUserId = 1;

                    // Save Bot Message with valid UserID
                    var botMsgId = InsertMessage(conversationId, botUserId, "Bot", botReply);

                    return Json(new
                    {
                        success = true,
                        userMessageId = msgId,
                        botMessageId = botMsgId
                    });
                }

                return Json(new { success = true, userMessageId = msgId });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SendUserMessage Error: {ex.Message}");
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SendHumanMessage(long conversationId, string text, HttpPostedFileBase image)
        {
            var uid = CurrentUserId;
            if (uid == null)
            {
                return Json(new { success = false, redirectLogin = true });
            }

            string role = CurrentUserRole;
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) && 
                !string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(role, "Quản lý", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = false, message = "Không có quyền." });
            }

            if (!CanAccessConversation(conversationId, uid.Value, role))
            {
                return Json(new { success = false, message = "Không có quyền." });
            }

            string imageUrl = null;
            if (image != null && image.ContentLength > 0)
            {
                imageUrl = SaveChatImage(image);
                if (imageUrl == null)
                {
                    return Json(new { success = false, message = "Ảnh không hợp lệ." });
                }
            }

            var payload = new ChatPayload_65131708
            {
                Text = string.IsNullOrWhiteSpace(text) ? null : text.Trim(),
                ImageUrl = imageUrl
            };

            long msgId = InsertMessage(conversationId, uid.Value, string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "Poster", payload);

            // EF: Update conversation
            var conv = db.ChatConversations.Find(conversationId);
            if (conv != null)
            {
                conv.HasHumanResponded = true;
                conv.UpdatedAt = DateTime.Now;
                conv.LastHumanMessageAt = DateTime.Now;
                if (conv.AssignedPosterId == null && string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase))
                {
                    conv.AssignedPosterId = uid.Value;
                }
                db.SaveChanges();
            }

            return Json(new { success = true, messageId = msgId });
        }

        [HttpPost]
        public JsonResult ToggleBot(long conversationId, bool enable)
        {
            var uid = CurrentUserId;
            if (uid == null) return Json(new { success = false, message = "Vui lòng đăng nhập." });

            string role = CurrentUserRole;
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) && 
                !string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(role, "Quản lý", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện." });
            }

            var conv = db.ChatConversations.Find(conversationId);
            if (conv == null) return Json(new { success = false, message = "Hội thoại không tồn tại." });

            // Logic: Bot ON => HasHumanResponded = false
            //        Bot OFF => HasHumanResponded = true
            conv.HasHumanResponded = !enable;
            
            db.SaveChanges();

            return Json(new { success = true, isBotActive = enable });
        }

        [HttpGet]
        public JsonResult GetConversations()
        {
            var uid = CurrentUserId;
            if (uid == null)
            {
                return Json(new { success = false, redirectLogin = true }, JsonRequestBehavior.AllowGet);
            }

            string role = CurrentUserRole;
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) && 
                !string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(role, "Quản lý", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = false, message = "Không có quyền." }, JsonRequestBehavior.AllowGet);
            }

            // EF: Get conversations for admin/poster - Include both User navigations
            IQueryable<ChatConversation> convQuery = db.ChatConversations
                .Include(c => c.User)    // Customer/User who started conversation
                .Include(c => c.User1);  // Assigned Poster

            if (string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase))
            {
                // Poster only sees conversations assigned to them
                convQuery = convQuery.Where(c => c.AssignedPosterId == uid.Value);
            }
            // Admin & Quản lý: See ALL conversations (no filter)

            // Execute the conversation query first to close the reader and avoid MARS issues
            var activeConversations = convQuery
                .OrderByDescending(c => c.UpdatedAt)
                .ToList();

            var list = activeConversations
                .Select(c =>
                {
                    // Explicitly fetch user info to avoid null navigation properties
                    var user = db.Users.Find(c.UserId);
                    
                    string displayName = "Khách hàng";
                    if (user != null)
                    {
                        displayName = !string.IsNullOrEmpty(user.HoTen) ? user.HoTen : 
                                     !string.IsNullOrEmpty(user.Username) ? user.Username : 
                                     "Khách hàng";
                    }
                    else
                    {
                        // User not found - this is the problem!
                        System.Diagnostics.Debug.WriteLine($"WARNING: User {c.UserId} not found in database!");
                    }

                    string assignedPosterName = null;
                    if (c.AssignedPosterId.HasValue)
                    {
                        var poster = db.Users.Find(c.AssignedPosterId.Value);
                        assignedPosterName = poster?.HoTen ?? poster?.Username;
                    }

                    bool isUnread = c.LastUserMessageAt != null && (c.LastHumanMessageAt == null || c.LastUserMessageAt > c.LastHumanMessageAt);
                    
                    // Debug info for message snippet
                    var snippet = GetSnippetSafe(db, c.ConversationId);

                    return new
                    {
                        ConversationId = c.ConversationId,
                        UserId = c.UserId,
                        DisplayName = displayName,
                        HasHumanResponded = c.HasHumanResponded,
                        AssignedPosterId = c.AssignedPosterId,
                        AssignedPosterName = assignedPosterName,
                        UpdatedAt = c.UpdatedAt.ToString("dd/MM/yyyy HH:mm"),
                        IsUnread = isUnread,
                        UserAvatarUrl = (!string.IsNullOrEmpty(user?.HinhAnh) && !user.HinhAnh.StartsWith("http")) ? "/Images/Avatars/" + user.HinhAnh : user?.HinhAnh,
                        LastMessageSnippet = snippet,
                        LastMessageTime = c.LastUserMessageAt > c.LastHumanMessageAt ? c.LastUserMessageAt : (c.LastHumanMessageAt ?? c.LastUserMessageAt)
                    };
                })
                .ToList();

            return Json(new { success = true, conversations = list }, JsonRequestBehavior.AllowGet);
        }

        private string GetSnippetSafe(QLKDNLTPDD_65131708Entities context, long conversationId)
        {
            // Select object to distinguish between "No row" and "Null Payload"
            var msgObj = context.ChatMessages
                .Where(m => m.ConversationId == conversationId)
                .OrderByDescending(m => m.CreatedAt)
                .Select(m => new { m.PayloadJson })
                .FirstOrDefault();

            if (msgObj == null) return null; // Absolutely no messages -> "Chưa có tin nhắn"

            // Message exists. Try to parse payload.
            var snippet = GetMessageSnippet(msgObj.PayloadJson);
            
            // If parsing failed or payload was null/empty, fallback to generic text because we KNOW a message exists.
            if (string.IsNullOrEmpty(snippet)) return "Tin nhắn...";
            
            return snippet;
        }

        // Helper to parse snippet
        private string GetMessageSnippet(string json)
        {
            if (string.IsNullOrEmpty(json)) 
            {
                
                 return null; 
            }
            try
            {
                var p = JsonConvert.DeserializeObject<ChatPayload_65131708>(json);
                if (!string.IsNullOrEmpty(p.Text)) return p.Text.Length > 50 ? p.Text.Substring(0, 50) + "..." : p.Text;
                if (p.ImageUrl != null) return "[Hình ảnh]";
                if (p.Products != null && p.Products.Any()) return "[Sản phẩm]";
                if (p.Recipes != null && p.Recipes.Any()) return "[Công thức]";
                return "Tin nhắn mới";
            }
            catch { return "Tin nhắn..."; }
        }

        /// <summary>
        /// Get unassigned conversations for the queue (Poster only)
        /// </summary>
        [HttpGet]
        public JsonResult GetQueueConversations()
        {
            var uid = CurrentUserId;
            if (uid == null)
            {
                return Json(new { success = false, redirectLogin = true }, JsonRequestBehavior.AllowGet);
            }

            string role = CurrentUserRole;
            // Posters, Admin, and Quản lý can see the queue
            if (!string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) && 
                !string.Equals(role, "Quản lý", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = false, message = "Không có quyền." }, JsonRequestBehavior.AllowGet);
            }

            // Get unassigned conversations that haven't been responded to by humans
            var queueItems = db.ChatConversations
                .Include(c => c.User)
                .Where(c => c.AssignedPosterId == null && c.HasHumanResponded == false)
                .OrderBy(c => c.CreatedAt) // FIFO - oldest first
                    .AsEnumerable() // Switch to client evaluation
                .Select(c =>
                {
                    // Explicitly fetch user to ensure name is loaded
                    var user = db.Users.Find(c.UserId);
                    string displayName = "Khách hàng";
                    if (user != null)
                    {
                        displayName = !string.IsNullOrEmpty(user.HoTen) ? user.HoTen :
                                     !string.IsNullOrEmpty(user.Username) ? user.Username :
                                     "Khách hàng";
                    }

                    var waitTime = DateTime.Now - c.CreatedAt;
                    string waitingTime;
                    
                    if (waitTime.TotalMinutes < 1)
                        waitingTime = "Vừa xong";
                    else if (waitTime.TotalMinutes < 60)
                        waitingTime = $"{(int)waitTime.TotalMinutes} phút";
                    else if (waitTime.TotalHours < 24)
                        waitingTime = $"{(int)waitTime.TotalHours} giờ";
                    else
                        waitingTime = $"{(int)waitTime.TotalDays} ngày";

                    string userAvatar = user?.HinhAnh;
                    if (!string.IsNullOrEmpty(userAvatar) && !userAvatar.StartsWith("http"))
                    {
                        userAvatar = "/Images/Avatars/" + userAvatar;
                    }

                    return new
                    {
                        ConversationId = c.ConversationId,
                        UserId = c.UserId,
                        DisplayName = displayName,
                        UserAvatarUrl = (!string.IsNullOrEmpty(user?.HinhAnh) && !user.HinhAnh.StartsWith("http")) ? "/Images/Avatars/" + user.HinhAnh : user?.HinhAnh,
                        WaitingTime = waitingTime,
                        CreatedAt = c.CreatedAt.ToString("dd/MM/yyyy HH:mm")
                    };
                })
                .ToList();

            return Json(new { success = true, queue = queueItems }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetUnreadCount()
        {
            var uid = CurrentUserId;
            if (uid == null) return Json(new { success = true, count = 0 }, JsonRequestBehavior.AllowGet);

            string role = CurrentUserRole;
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) && 
                !string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(role, "Quản lý", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = true, count = 0 }, JsonRequestBehavior.AllowGet);
            }

            var query = db.ChatConversations.AsQueryable();

            if (string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase))
            {
                // Poster: Only check assigned conversations
                query = query.Where(c => c.AssignedPosterId == uid.Value);
            }
            
            var unreadList = query
                .Where(c => c.LastUserMessageAt != null)
                .Select(c => new 
                { 
                    c.LastUserMessageAt, 
                    c.LastHumanMessageAt 
                })
                .ToList();

            // Client-side evaluation to avoid complex null comparison issues in EF/SQL
            int count = unreadList.Count(c => c.LastHumanMessageAt == null || c.LastUserMessageAt > c.LastHumanMessageAt);

            return Json(new { success = true, count = count }, JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// Assign a conversation to the current Poster (Manual Pick-up)
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult JoinChat(long conversationId)
        {
            var uid = CurrentUserId;
            if (uid == null)
            {
                return Json(new { success = false, redirectLogin = true });
            }

            string role = CurrentUserRole;
            if (!string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = false, message = "Chỉ Poster mới có thể tiếp nhận hội thoại." });
            }

            // Find the conversation
            var conv = db.ChatConversations.Find(conversationId);
            if (conv == null)
            {
                return Json(new { success = false, message = "Không tìm thấy cuộc hội thoại." });
            }

            // Race condition protection: Check if already assigned
            if (conv.AssignedPosterId != null)
            {
                var assignedPoster = db.Users.Find(conv.AssignedPosterId);
                string posterName = assignedPoster?.HoTen ?? assignedPoster?.Username ?? "người khác";
                return Json(new { success = false, message = $"Cuộc hội thoại đã được tiếp nhận bởi {posterName}." });
            }

            // Assign to current Poster
            conv.AssignedPosterId = uid.Value;
            conv.UpdatedAt = DateTime.Now;
            
            try
            {
                db.SaveChanges();
                return Json(new { success = true, message = "Đã tiếp nhận cuộc hội thoại thành công!" });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"JoinChat Error: {ex.Message}");
                return Json(new { success = false, message = "Lỗi khi tiếp nhận. Vui lòng thử lại." });
            }
        }


        [HttpGet]
        public JsonResult GetConversationMessages(long conversationId, long sinceId = 0)
        {
            try
            {
                var uid = CurrentUserId;
                if (uid == null)
                {
                    return Json(new { success = false, redirectLogin = true }, JsonRequestBehavior.AllowGet);
                }

                string role = CurrentUserRole;
                if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) && 
                    !string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(role, "Quản lý", StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new { success = false, message = "Không có quy định." }, JsonRequestBehavior.AllowGet);
                }

                if (!CanAccessConversation(conversationId, uid.Value, role))
                {
                    return Json(new { success = false, message = "Không có quy định." }, JsonRequestBehavior.AllowGet);
                }

                // EF: Get messages for admin/poster
                var messages = db.ChatMessages
                    .Where(m => m.ConversationId == conversationId && m.MessageId > sinceId)
                    .OrderBy(m => m.MessageId)
                    .ToList()
                    .Select(m =>
                    {
                        ChatPayload_65131708 payload = null;
                        if (!string.IsNullOrWhiteSpace(m.PayloadJson))
                        {
                            try { payload = JsonConvert.DeserializeObject<ChatPayload_65131708>(m.PayloadJson); }
                            catch { /* Ignore bad JSON */ }
                        }

                        return new ChatMessageDto_65131708
                        {
                            Id = m.MessageId,
                            UserId = m.UserId,
                            SenderRole = m.SenderRole,
                            CreatedAt = m.CreatedAt,
                            Payload = payload
                        };
                    })
                    .ToList();

                return Json(new { success = true, messages = messages }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi tải tin nhắn: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        private long GetOrCreateConversationForUser(long userId)
        {
            // EF: Get existing conversation
            var existing = db.ChatConversations
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.ConversationId)
                .Select(c => c.ConversationId)
                .FirstOrDefault();

            if (existing > 0) return existing;

            // EF: Create new conversation
            var newConv = new ChatConversation
            {
                UserId = userId,
                HasHumanResponded = false,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            db.ChatConversations.Add(newConv);
            db.SaveChanges();
            return newConv.ConversationId;
        }

        private long InsertMessage(long conversationId, long userId, string senderRole, ChatPayload_65131708 payload)
        {
            // EF: Insert message
            var msg = new ChatMessage
            {
                ConversationId = conversationId,
                UserId = userId,
                SenderRole = senderRole,
                PayloadJson = JsonConvert.SerializeObject(payload),
                CreatedAt = DateTime.Now
            };
            db.ChatMessages.Add(msg);
            db.SaveChanges();
            return msg.MessageId;
        }

        private void UpdateConversationTimestamps(long conversationId, DateTime? lastUserMessageAt = null)
        {
            // EF: Update timestamps
            var conv = db.ChatConversations.Find(conversationId);
            if (conv != null)
            {
                conv.UpdatedAt = DateTime.Now;
                if (lastUserMessageAt.HasValue)
                {
                    conv.LastUserMessageAt = lastUserMessageAt.Value;
                }
                db.SaveChanges();
            }
        }

        private bool CanAccessConversation(long conversationId, long currentUserId, string role)
        {
            role = role ?? "";

            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) || 
                string.Equals(role, "Quản lý", StringComparison.OrdinalIgnoreCase))
            {
                return true; // Admin/Manager can access all conversations
            }

            // EF: Check access
            var conv = db.ChatConversations.Find(conversationId);
            if (conv == null) return false;

            if (string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase))
            {
                // Poster can ONLY access conversations assigned to them (conversation locking)
                return conv.AssignedPosterId == currentUserId;
            }

            // Regular users can only access their own conversations
            long ownerId = conv.UserId;
            return ownerId == currentUserId;
        }

        private string SaveChatImage(HttpPostedFileBase file)
        {
            string ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(ext)) return null;

            ext = ext.ToLowerInvariant();
            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            if (!allowed.Contains(ext)) return null;

            if (file.ContentLength > 5 * 1024 * 1024) return null;

            var uploadFolder = Server.MapPath("~/Images/ChatUploads/");
            if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);

            string uniqueFileName = "chat_" + Guid.NewGuid().ToString("N").Substring(0, 12) + ext;
            string path = Path.Combine(uploadFolder, uniqueFileName);
            file.SaveAs(path);

            return Url.Content("~/Images/ChatUploads/" + uniqueFileName);
        }

        [HttpPost]
        public JsonResult MarkRead(long conversationId)
        {
            var uid = CurrentUserId;
            if (uid == null) return Json(new { success = false });

            string role = CurrentUserRole;
            // Only Admin/Poster can mark as read
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) && 
                !string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(role, "Quản lý", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = false });
            }

            if (!CanAccessConversation(conversationId, uid.Value, role))
            {
                return Json(new { success = false });
            }

            // Only update timestamp if it was unread or forced
            var conv = db.ChatConversations.Find(conversationId);
            if (conv != null)
            {
                // Logic: Unread if User msg > Human msg
                bool isUnread = conv.LastUserMessageAt != null && (conv.LastHumanMessageAt == null || conv.LastUserMessageAt > conv.LastHumanMessageAt);
                
                if (isUnread)
                {
                    conv.LastHumanMessageAt = DateTime.Now;
                    db.SaveChanges();
                    return Json(new { success = true, marked = true });
                }
            }
            return Json(new { success = true, marked = false }); 
        }

        private async Task<ChatPayload_65131708> BuildBotReplyAsync(string userText, long conversationId = 0, byte[] imageBytes = null, string imageMimeType = null)
        {
            var payload = new ChatPayload_65131708();
            var normalized = (userText ?? "").Trim();
            List<MonAn> recipes = new List<MonAn>();
            if (!string.IsNullOrWhiteSpace(normalized))
            {
                var toxicWords = db.TuViPhams
                    .Where(tv => tv.TuKhoa != null)
                    .Select(tv => tv.TuKhoa.ToLower())
                    .ToList();

                var userTextLower = normalized.ToLower();
                
                bool isToxic = toxicWords.Any(word => 
                {
                    // Create regex pattern with word boundaries
                    var pattern = $@"\b{System.Text.RegularExpressions.Regex.Escape(word)}\b";
                    return System.Text.RegularExpressions.Regex.IsMatch(userTextLower, pattern);
                });

                if (isToxic)
                {
                    System.Diagnostics.Debug.WriteLine($"[TOXIC] MESSAGE DETECTED: {normalized}");

                    var hotIngredients = await db.NguyenLieux
                        .Where(nl => nl.IsDeleted == false)
                        .OrderByDescending(nl => nl.SoLuong) 
                        .Take(3)
                        .ToListAsync();

                    var ingredientNames = string.Join(", ", hotIngredients.Select(i => i.TenNguyenLieu));

                    payload.Text = $@"Xin lỗi, mình chưa hiểu rõ ý bạn lắm! 😔💔
                    Nhưng mình rất vui lòng giúp bạn tìm món ăn ngon nhất của shop nhé!
                    Hôm nay mình có {ingredientNames} siêu tươi mới về đây! 🌟🥬
                    Đang Flash Sale các món ăn giảm giá cực lớn! Bạn xem nhé! 🔥✨";

                    payload.Products = hotIngredients.Select(nl => new ChatProductCard_65131708
                    {
                        NguyenLieuID = nl.NguyenLieuID,
                        TenNguyenLieu = nl.TenNguyenLieu,
                        Gia = nl.Gia,
                        DonVi = nl.DonVi,
                        ImageUrl = GetProductImageUrl(nl.HinhAnh),
                        LinkUrl = Url.Action("Details", "SanPham_65131708", new { id = nl.NguyenLieuID })
                    }).ToList();

                    payload.Recipes = new List<ChatRecipeCard_65131708>();

                    return payload; // Return ngay, khong xu ly tiep
                }
            }
            // ============================================================
            // END TOXIC DETECTION
            // ============================================================

            var geminiService = new GeminiAIService();
            List<dynamic> matchedIngredients = new List<dynamic>();
            List<long> matchedIngredientIds = new List<long>(); // Proper typed list for EF queries
            
            if (geminiService.IsEnabled)
            {
                try
                {
                    // 1. Get Context
                    string contextStr = "";
                    if (conversationId > 0)
                    {
                        try
                        {
                            var contextService = new DVBgHT(db);
                            var bghtData = contextService.LayBgHTGanNhat(conversationId);
                            if (bghtData != null)
                            {
                                var sb = new System.Text.StringBuilder();
                                if (bghtData.SoNguoi.HasValue) sb.Append($"Nấu cho {bghtData.SoNguoi} người. ");
                                if (bghtData.CoTreEm) sb.Append("Có trẻ em. ");
                                contextStr = sb.ToString();
                            }
                        }
                        catch { }
                    }
                    
                    // --- TIME AWARENESS ---
                    var now = DateTime.Now;
                    string timeOfDay = "";
                    if (now.Hour >= 5 && now.Hour < 10) timeOfDay = "Buổi Sáng (gợi ý món ăn sáng, năng lượng)";
                    else if (now.Hour >= 10 && now.Hour < 14) timeOfDay = "Buổi Trưa (gợi ý món cơm, bún, mì, no bụng)";
                    else if (now.Hour >= 14 && now.Hour < 18) timeOfDay = "Buổi Chiều (gợi ý ăn vặt, chuẩn bị bữa tối)";
                    else if (now.Hour >= 18 && now.Hour < 22) timeOfDay = "Buổi Tối (gợi ý món ấm cúng gia đình, lẩu, nướng)";
                    else timeOfDay = "Đêm Khuya (gợi ý món nhẹ, ăn vặt)";
                    contextStr += $" [Thời gian hiện tại: {now:HH:mm}, {timeOfDay}]";
                    
                    // --- SPECIAL INSTRUCTION: SINGING & SALES ---
                    contextStr += " [LƯU Ý 1: Nếu người dùng yêu cầu hát (ví dụ: 'hát đi', 'hát bolero', 'rap đi'), hãy VUI VẺ ĐÁP ỨNG ngay. Hãy sáng tác lời bài hát (Lyrics) vui nhộn để 'hát' bằng văn bản. 2. TUÂN THỦ ĐÚNG THỂ LOẠI: Nếu là Bolero thì lời lẽ trữ tình, sướt mướt. Nếu Rap thì vần điệu, mạnh mẽ. 3. KHÔNG lặp lại lời cũ. 4. Hát xong hãy quay lại mời chào mua hàng một cách khéo léo, dễ thương.]";
                    
                    contextStr += " [LƯU Ý 2: Nếu người dùng hỏi 'bạn là ai', 'giới thiệu đi', hãy giới thiệu bản thân theo phong cách TÂM SỰ, thân tình của người bán hàng lâu năm (ví dụ: 'Tui bán ở cái chợ online này cũng ngót nghét mấy năm rồi cô bác ơi...', 'Sáng nào cũng phải dậy từ 3h sáng để gom hàng tươi rói về cho bà con nè...', 'Buôn bán vì cái tâm là chính, chứ lời lãi gì tầm này...'). Giọng điệu chân chất, gần gũi, hơi 'bà tám' xíu cho vui nhà vui cửa.]";
                    
                    contextStr += " [LƯU Ý 3: THỈNH THOẢNG (tùy hứng), hãy chêm vào 1 câu 'CHUYỆN VUI' (Humorous Story) ngắn gọn, dí dỏm về cuộc sống buôn bán. Ví dụ: 'Ăn món này xong là bảo đảm người yêu cũ tiếc đứt ruột đó đa...', 'Trời nắng này mà có bát canh chua thì chồng bỏ cơm quán... chạy về ăn với vợ liền!', 'Bà Tư đầu ngõ khen tui bán rẻ mà ngon, tui ngại đỏ cả mặt mà vẫn thấy đúng hihi...'. Mục đích là để khách CƯỜI.]";
                    // ----------------------

                    // 2. Fetch Menu IDs and Names to send to AI
                    var allDishes = await db.MonAns
                        .Where(m => m.TrangThai == 1)
                        .Select(m => new { m.MonAnID, m.TenMon })
                        .ToListAsync();

                    // Fetch ingredients list for AI suggestions
                    var allIngredients = await db.NguyenLieux
                        .Where(nl => nl.IsDeleted == false)
                        .Select(nl => new { nl.NguyenLieuID, nl.TenNguyenLieu, nl.DonVi })
                        .ToListAsync();

                    string menuJson = JsonConvert.SerializeObject(allDishes);
                    string ingredientsJson = JsonConvert.SerializeObject(allIngredients);
                    
                    // 2.5. Fetch Conversation History (last 10 messages for context)
                    List<ChatMessageDto_65131708> chatHistory = null;
                    try
                    {
                        chatHistory = db.ChatMessages
                            .Where(m => m.ConversationId == conversationId)
                            .OrderByDescending(m => m.MessageId)
                            .Take(10)
                            .ToList()
                            .Select(m => new ChatMessageDto_65131708
                            {
                                Id = m.MessageId,
                                UserId = m.UserId,
                                SenderRole = m.SenderRole,
                                CreatedAt = m.CreatedAt,
                                Payload = string.IsNullOrWhiteSpace(m.PayloadJson) 
                                    ? null 
                                    : JsonConvert.DeserializeObject<ChatPayload_65131708>(m.PayloadJson)
                            })
                            .OrderBy(m => m.Id) // Reverse to chronological order
                            .ToList();
                    }
                    catch (Exception histEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"Chat history fetch error: {histEx.Message}");
                        chatHistory = new List<ChatMessageDto_65131708>(); // Empty list if error
                    }

                    System.Diagnostics.Debug.WriteLine($"[SEARCH] Analyzing query: {normalized}");
                    // Extract keywords (split by spaces and clean)
                    var stopWords = new HashSet<string> { "bạn", "ban", "mình", "minh", "anh", "chi", "em", "ơi", "oi", "đi", "di", "hãy", "hay", "với", "voi", "là", "la", "gì", "gi", "nhé", "nhe", "muốn", "muon", "cần", "can", "tôi", "toi", "chào", "chao", "hi", "hello" };
                    var keywords = normalized.ToLower()
                        .Split(new[] { ' ', ',', '?', '!', '.' }, StringSplitOptions.RemoveEmptyEntries)
                        .Where(k => k.Length >= 2 && !stopWords.Contains(k)) // Filter stop words
                        .ToList();
                    
                    System.Diagnostics.Debug.WriteLine($"[KEYWORDS] Keywords extracted: {string.Join(", ", keywords)}");
                    if (imageBytes != null && imageBytes.Length > 0)
                    {
                         System.Diagnostics.Debug.WriteLine("[IMAGE] Image detected! Sending ALL ingredients to AI for visual recognition.");
                         // Convert anonymous type list to dynamic list for compatibility
                         matchedIngredients = allIngredients.Cast<dynamic>().ToList();
                    }
                    else
                    {
                        // RELAXED SEARCH LOGIC: Match ANY significant keyword
                        matchedIngredients = allIngredients
                            .Where(ing =>
                            {
                                var ingredientName = ing.TenNguyenLieu.ToLower();
                                var ingredientNameNoAccent = RemoveDiacritics(ingredientName);
                      
                                
                                int matchCount = 0;
                                foreach (var keyword in keywords)
                                {
                                    var kwNoAccent = RemoveDiacritics(keyword);
                                    if (ingredientName.Contains(keyword) || ingredientNameNoAccent.Contains(kwNoAccent))
                                    {
                                        matchCount++;
                                    }
                                }
                                
                                // Return true if at least one keyword matches
                                return matchCount > 0;
                            })
                            .Cast<dynamic>()
                            .ToList();
                        
                        // Extract IDs immediately for EF compatibility
                        matchedIngredientIds = matchedIngredients.Select(i => (long)i.NguyenLieuID).ToList();
                        
                        System.Diagnostics.Debug.WriteLine($"[SUCCESS] Backend found {matchedIngredients.Count} matching ingredients via RELAXED SEARCH");
                    }
                    
                    // If we found matches (or sent all for image), send to AI
                    string filteredIngredientsJson = matchedIngredients.Any() 
                        ? JsonConvert.SerializeObject(matchedIngredients)
                        : "[]"; // Empty list if nothing found

                    
                    System.Diagnostics.Debug.WriteLine($"[FILTER] Filtered Ingredients JSON: {filteredIngredientsJson}");
                    
                    // 4. Call AI with Menu and FILTERED Ingredients
                    var aiResult = await geminiService.GetResponseAsync(normalized, contextStr, menuJson, filteredIngredientsJson, chatHistory, imageBytes, imageMimeType);

                    if (aiResult != null)
                    {
                        // FALLBACK LOGIC: If backend found ingredients but AI didn't populate IDs, force it
                        // BUT: Do not overwrite if AI has a good message (e.g. self-intro). Appending is safer.
                        if (matchedIngredients.Any() && 
                            (aiResult.SuggestedIngredientIds == null || !aiResult.SuggestedIngredientIds.Any()))
                        {
                            System.Diagnostics.Debug.WriteLine("[WARNING] AI FAILED TO POPULATE IDs! Forcing backend results...");
                            aiResult.SuggestedIngredientIds = matchedIngredients.Select(i => (long)i.NguyenLieuID).ToList();
                            
                            // Create clear two-part message: Ingredients FIRST, then dishes
                            var ingredientNames = string.Join(", ", matchedIngredients.Select(i => i.TenNguyenLieu));

                            // APPEND instead of REPLACE to preserve AI's personality/intro
                            aiResult.Message += $"\n\n🥬 Sẵn tiện giới thiệu, bên mình đang có {ingredientNames} tươi ngon nè! 👇";
                        }
                        
                        // CROSS-SELL STRATEGY: If we have ingredients, suggest dishes that use them
                        // Always run this when backend finds ingredients (don't depend on AI suggestions)
                        if (matchedIngredients.Any())
                        {
                            System.Diagnostics.Debug.WriteLine("[CROSS-SELL] Finding dishes that use these ingredients...");
                            
                            // Find dishes that use any of the matched ingredients
                            // Use pre-extracted typed list instead of dynamic
                            var ingredientIds = matchedIngredientIds.ToList();
                            var relatedDishIds = await db.MonAn_NguyenLieu
                                .Where(ct => ingredientIds.Contains(ct.NguyenLieuID))
                                .Select(ct => ct.MonAnID)
                                .Distinct()
                                .Take(3) // Top 3 related dishes
                                .ToListAsync();
                            
                            if (relatedDishIds.Any())
                            {
                                aiResult.SuggestedDishIds = relatedDishIds;
                                System.Diagnostics.Debug.WriteLine($"[SUCCESS] Added {relatedDishIds.Count} related dishes for cross-sell!");
                                
                                // Get dish names for better presentation
                                var relatedDishes = await db.MonAns
                                    .Where(m => relatedDishIds.Contains(m.MonAnID))
                                    .Select(m => m.TenMon)
                                    .ToListAsync();
                                
                                var ingredientNames = string.Join(", ", matchedIngredients.Select(i => i.TenNguyenLieu));
                                
                                // Check if there's an active Flash Sale (reuse 'now' from outer scope)
                                var hasFlashSale = await db.KhuyenMais
                                    .AnyAsync(km => km.TenChuongTrinh.Contains("Flash Sale") && 
                                                   km.NgayBatDau <= now && 
                                                   km.NgayKetThuc >= now);
                                
                                var flashSaleText = hasFlashSale ? " 💥 Đang có Flash Sale HOT đó! 🔥" : "";
                                
                                // Build dish list with simpler bullet points (remove repetitive suffix)
                                var dishList = string.Join("\n", relatedDishes.Select(dish => $"• {dish}"));
                                
                                // REPLACE AI's message part about dishes (remove fake suggestions)
                                aiResult.Message = System.Text.RegularExpressions.Regex.Replace(
                                    aiResult.Message, 
                                    @"Bạn có thể[^🔥]*?(nha!|á!)", 
                                    "", 
                                    System.Text.RegularExpressions.RegexOptions.Singleline
                                );
                                
                                // Randomize the sales pitch to avoid repetition
                                aiResult.Message += GetRandomSalesPitch(dishList, flashSaleText);
                            }
                        }
                        
                        payload.Text = aiResult.Message;

                        // 4. STRICT Logic: Retrieve recipes ONLY if AI suggests IDs
                        // If AI returns an empty list, we show NO dishes (recipes list remains empty)
                        if (aiResult.SuggestedDishIds != null && aiResult.SuggestedDishIds.Any())
                        {
                            recipes = await db.MonAns
                                .Where(m => aiResult.SuggestedDishIds.Contains(m.MonAnID))
                                .ToListAsync();
                        }

                        // NOTE: Removed the 'else' block that fell back to Top 3.
                        // Now, if AI says nothing about dishes, no dishes are shown.

                        // Map to ViewModel
                        payload.Recipes = recipes.Select(m => new ChatRecipeCard_65131708
                        {
                            MonAnID = m.MonAnID,
                            TenMon = m.TenMon,
                            ImageUrl = GetProductImageUrl(m.HinhAnh),
                            LinkUrl = Url.Action("Details", "CongThuc_65131708", new { id = m.MonAnID })
                        }).ToList();

                        // 5. Fetch Ingredients - PRIORITIZE BACKEND MATCHES OVER AI SUGGESTIONS
                        // If backend found exact ingredient matches, use those FIRST (most relevant)
                        List<NguyenLieu> ingredientsToShow = new List<NguyenLieu>();
                        
                        if (matchedIngredients.Any())
                        {
                            // Backend found exact matches - USE THESE (highest priority)
                            System.Diagnostics.Debug.WriteLine($"✅ Using {matchedIngredients.Count} backend-matched ingredients (exact search results)");

                            // Use pre-extracted typed list that we created earlier
                            var matchedIds = matchedIngredientIds.ToList();
                            ingredientsToShow = await db.NguyenLieux
                                .Where(nl => matchedIds.Contains(nl.NguyenLieuID))
                                .ToListAsync();
                        }
                        else if (aiResult.SuggestedIngredientIds != null && aiResult.SuggestedIngredientIds.Any())
                        {
                            // No backend matches - use AI suggestions as fallback
                            System.Diagnostics.Debug.WriteLine($"ℹ️ Using {aiResult.SuggestedIngredientIds.Count} AI-suggested ingredients (fallback)");
                            ingredientsToShow = await db.NguyenLieux
                                .Where(nl => aiResult.SuggestedIngredientIds.Contains(nl.NguyenLieuID))
                                .ToListAsync();
                        }

                        if (ingredientsToShow.Any())
                        {
                            payload.Products = ingredientsToShow.Select(nl => new ChatProductCard_65131708
                            {
                                NguyenLieuID = nl.NguyenLieuID,
                                TenNguyenLieu = nl.TenNguyenLieu,
                                Gia = nl.Gia,
                                DonVi = nl.DonVi,
                                ImageUrl = GetProductImageUrl(nl.HinhAnh),
                                LinkUrl = Url.Action("Details", "SanPham_65131708", new { id = nl.NguyenLieuID })
                            }).ToList();
                        }
                        else
                        {
                            payload.Products = new List<ChatProductCard_65131708>();
                        }
                        
                        bool userSearchingIngredients = matchedIngredients.Any();
                        
                        if (!userSearchingIngredients && aiResult.SuggestedDishIds != null && aiResult.SuggestedDishIds.Any())
                        {
                            System.Diagnostics.Debug.WriteLine("💰 UP-SELL: Adding ingredients from dishes...");
                            var dishIngredientIds = await db.MonAn_NguyenLieu
                                .Where(ct => aiResult.SuggestedDishIds.Contains(ct.MonAnID))
                                .Select(ct => ct.NguyenLieuID)
                                .Distinct()
                                .ToListAsync();
                            
                            if (dishIngredientIds.Any())
                            {
                                var dishIngredients = await db.NguyenLieux
                                    .Where(nl => dishIngredientIds.Contains(nl.NguyenLieuID) && nl.IsDeleted == false)
                                    .ToListAsync();
                                
                                // Merge with existing (avoid duplicates)
                                var existingIds = payload.Products.Select(p => p.NguyenLieuID).ToHashSet();
                                var newProducts = dishIngredients
                                    .Where(ing => !existingIds.Contains(ing.NguyenLieuID))
                                    .Select(nl => new ChatProductCard_65131708
                                    {
                                        NguyenLieuID = nl.NguyenLieuID,
                                        TenNguyenLieu = nl.TenNguyenLieu,
                                        Gia = nl.Gia,
                                        DonVi = nl.DonVi,
                                        ImageUrl = GetProductImageUrl(nl.HinhAnh),
                                        LinkUrl = Url.Action("Details", "SanPham_65131708", new { id = nl.NguyenLieuID })
                                    })
                                    .ToList();
                                
                                payload.Products = payload.Products.Concat(newProducts).ToList();
                                System.Diagnostics.Debug.WriteLine($"✅ Added {newProducts.Count} ingredients!");
                            }
                        }
                        else if (userSearchingIngredients)
                        {
                            System.Diagnostics.Debug.WriteLine("⚠️ UP-SELL SKIPPED: User is searching for ingredients directly, not showing dish ingredients to avoid confusion.");
                        }
                        
                        if (string.IsNullOrWhiteSpace(payload.Text))
                        {
                            // If AI returns empty text (e.g. filtered), force fallback
                            throw new Exception("AI trả về nội dung rỗng (có thể bị Safety Block).");
                        }

                        return payload;
                    }
                }
                catch (Exception ex)
                {
                    // Log error
                    System.Diagnostics.Debug.WriteLine($"🤖💀 AI SERVICE EXCEPTION: {ex.Message}");
                    // Fallback: If we have matched ingredients, show them!
                    if (matchedIngredients.Any())
                    {
                        var ingredientNames = string.Join(", ", matchedIngredients.Select(i => (string)i.TenNguyenLieu));
                        payload.Text = $"Hien tai he thong AI dang ban, nhung minh tim thay cac san pham phu hop: {ingredientNames}";
                        
                        // Populate products from backend match
                        var matchedIds = matchedIngredients.Select(m => (long)m.NguyenLieuID).ToList();
                        var fallbackProducts = await db.NguyenLieux
                            .Where(nl => matchedIds.Contains(nl.NguyenLieuID))
                            .ToListAsync();
                             
                        payload.Products = fallbackProducts.Select(nl => new ChatProductCard_65131708
                        {
                            NguyenLieuID = nl.NguyenLieuID,
                            TenNguyenLieu = nl.TenNguyenLieu,
                            Gia = nl.Gia,
                            DonVi = nl.DonVi,
                            ImageUrl = GetProductImageUrl(nl.HinhAnh),
                            LinkUrl = Url.Action("Details", "SanPham_65131708", new { id = nl.NguyenLieuID })
                        }).ToList();

                        return payload;
                    }
                }
            }

            // Fallback only happens if AI Service is DISABLED or CRASHED completely AND no ingredients found
            System.Diagnostics.Debug.WriteLine("🛟 FALLBACK: Dùng BuildBotReply do AI thất bại hoàn toàn");
            return BuildBotReply(normalized, conversationId);
        }

        // ==========================================================
        // FALLBACK METHOD (Synchronous) - Only used if AI is completely down
        // ==========================================================
        private ChatPayload_65131708 BuildBotReply(string userText, long conversationId = 0)
        {
            var payload = new ChatPayload_65131708();
            var normalized = (userText ?? "").Trim();

            // Default fallback message
            payload.Text = "Xin lỗi, hiện tại hệ thống AI đang bận. Bạn vui lòng thử lại sau nhé!";

            // We do NOT return any recipes in fallback mode unless specifically asked, 
            // to avoid the "always showing top 3" issue.

            return payload;
        }

        // ==========================================================
        // HELPERS
        // ==========================================================
        private string GetRandomSalesPitch(string dishList, string flashSaleText)
        {
            var r = new Random();
            int option = r.Next(1, 6); // 1 to 5

            switch (option)
            {
                case 1:
                    return $"\n\nMấy món này nấu với nguyên liệu trên là 'nhức nách' luôn nè khách ơi! 🍲✨:\n" +
                           $"{dishList}\n" +
                           $"Mua về nấu liền cho nóng, đảm bảo cả nhà khen tấm tắc luôn! 🥰\n\n" +
                           $"Chốt đơn ngay kẻo lỡ đồ tươi giá tốt nè khách yêu ơi! 🛒💃{flashSaleText}";
                case 2: 
                    return $"\n\nTrời ơi tin được không, nấu mấy món này là 'hao cơm' lắm à nha! 🍚😋:\n" +
                           $"{dishList}\n" +
                           $"Nguyên liệu đang tươi rói, không mua là tiếc hùi hụi luôn đó đa! 😉\n\n" +
                           $"Nhanh tay bỏ giỏ chốt đơn đi khách mình ơi! 🛒🔥{flashSaleText}";
                case 3:
                     return $"\n\nKhách yêu ơi, tính nấu gì chưa? Triển ngay mấy món này là chuẩn bài! 👌👨‍🍳:\n" +
                           $"{dishList}\n" +
                           $"Đảm bảo chồng khen ngon, con khen giỏi luôn nè! ❤️\n\n" +
                           $"Mại dô mại dô! Mua ngay kẻo hết đồ tươi ngon nào! 🛒💨{flashSaleText}";
                case 4:
                     return $"\n\nÊ hê, nhìn thực đơn này là thấy 'đói bụng' rồi đúng không nè? 🤤🍕:\n" +
                           $"{dishList}\n" +
                           $"Toàn món cực phẩm, nấu cái vèo là có bữa cơm ngon lành cành đào!\n\n" +
                           $"Bấm mua liền tay, nhận ngay đồ tốt nha khách ơi! 🛒🎁{flashSaleText}";
                default:
                     return $"\n\nGợi ý 'đỉnh của chóp' cho khách yêu nè, ăn là ghiền! 🏆🥢:\n" +
                           $"{dishList}\n" +
                           $"Hàng bên em bao tươi, bao ngon, nấu món nào cũng 'bá cháy' bọ chét!\n\n" +
                           $"Chần chờ gì nữa mà không chốt đơn ngay đi nào! 🛒🚀{flashSaleText}";
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }

        // Helper to get correct image URL
        private string GetProductImageUrl(string imageName)
        {
            if (string.IsNullOrWhiteSpace(imageName)) return Url.Content("~/Images/logoanuong.png");

            // Handle known missing files
            if (imageName.ToLower().Contains("botgao")) return Url.Content("~/Images/logoanuong.png"); // Placeholder for missing botgao

            // If it's already an absolute URL or path
            if (imageName.StartsWith("http") || imageName.StartsWith("/")) return imageName;

            // 1. Check in NguyenLieu folder (Priority)
            // Use Path.Combine for correct separator handling
            string pathNguyenLieu = Path.Combine(Server.MapPath("~/Images/NguyenLieu/"), imageName);
            if (System.IO.File.Exists(pathNguyenLieu))
            {
                return Url.Content("~/Images/NguyenLieu/" + imageName);
            }
            
            // 2. BLIND TRUST FALLBACK for specific files we verified visually but code missed
            // (Sometimes MapPath/File.Exists acts up in dev env)
            if (imageName.Contains("longga") || imageName.Contains("dauhunon"))
            {
                 return Url.Content("~/Images/NguyenLieu/" + imageName);
            }

            // 3. Fallback to root (Legacy)
            return Url.Content("~/Images/" + imageName);
        }

        // Helper function to remove Vietnamese diacritics for flexible searching
        private string RemoveDiacritics(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text;
            
            var normalizedString = text.Normalize(NormalizationForm.FormD);
            var stringBuilder = new System.Text.StringBuilder();

            foreach (var c in normalizedString)
            {
                var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
                if (unicodeCategory != UnicodeCategory.NonSpacingMark)
                {
                    stringBuilder.Append(c);
                }
            }

            return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
