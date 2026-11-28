using System.ComponentModel.DataAnnotations.Schema;

namespace WalletDiet.Models
{
    public class BudgetSlip
    {
        public int Id { get; set; }
        public int BudgetId { get; set; }
        public Budget Budget { get; set; } = null!;

        [Column(TypeName = "decimal(18,2)")]
        public decimal InitialBalance { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAdded { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalRemoved { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalExpenses { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal FinalBalance { get; set; }

        public DateTime CompletedAt { get; set; }

        public ICollection<BudgetSlipCategory> Categories { get; set; } = new List<BudgetSlipCategory>();
    }
}
