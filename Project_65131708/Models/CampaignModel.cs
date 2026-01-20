using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Project_65131708.Models
{
    public class CampaignModel
    {
        public string Ten { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public int? Discount { get; set; }
        public int Count { get; set; }
    }
}
