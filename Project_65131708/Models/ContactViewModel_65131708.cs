using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace Project_65131708.Models 
{
    public class ContactViewModel_65131708
    {
        [Display(Name = "Tên của bạn")]
        [Required(ErrorMessage = "Vui lòng nhập tên của bạn.")]
        public string YourName { get; set; }

        [Display(Name = "Email của bạn")]
        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        public string YourEmail { get; set; }

        [Display(Name = "Tiêu đề")]
        [Required(ErrorMessage = "Vui lòng nhập tiêu đề.")]
        public string Subject { get; set; }

        [Display(Name = "Tin nhắn")]
        [Required(ErrorMessage = "Vui lòng nhập tin nhắn.")]
        public string Message { get; set; }
    }
}
