using System.Data.Entity;

namespace Project_65131708.Models
{
    /// <summary>
    /// Partial class extension for QLKDNLTPDD_65131708Entities
    /// Adding new DbSets for AI Chatbot features
    /// </summary>
    public partial class QLKDNLTPDD_65131708Entities
    {
        // AI Chatbot Enhancement - Phase 1 Tables
        public virtual DbSet<ChatConversation> ChatConversations { get; set; }
        public virtual DbSet<ChatMessage> ChatMessages { get; set; }
        public virtual DbSet<SoThich> SoThich { get; set; }
        public virtual DbSet<BgHT> BgHT { get; set; }
        
        // NOTE: Reusing existing MonAn_NguyenLieu table instead of creating LKMonNL_65131708
    }
}
