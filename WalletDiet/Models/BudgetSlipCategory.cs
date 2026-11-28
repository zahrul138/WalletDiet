using System.ComponentModel.DataAnnotations.Schema;

namespace WalletDiet.Models
{
    public class BudgetSlipCategory
    {
        public int Id { get; set; }

        public int BudgetSlipId { get; set; }

        public BudgetSlip BudgetSlip { get; set; } = null!;

        public string Category { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }
    }
}