using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace adonet2.Models
{
    public abstract class BaseEntity
    {
        private List<string> _changedProperties = new List<string>();
        public bool FullUpdate { get; set; } = false;

        public List<string> GetChangedProperties() => _changedProperties;

        protected void OnPropertyChanged(string propertyName)
        {
            if (!_changedProperties.Contains(propertyName))
            {
                _changedProperties.Add(propertyName);
            }
        }
    }

    [Table("Products")]
    public class Product : BaseEntity
    {
        private int _id;
        private string _name = string.Empty;
        private decimal _price;
        private int _categoryId;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id 
        { 
            get => _id; 
            set { _id = value; OnPropertyChanged(nameof(Id)); } 
        }

        [Column("ProductName")]
        public string Name 
        { 
            get => _name; 
            set { _name = value; OnPropertyChanged(nameof(Name)); } 
        }

        public decimal Price 
        { 
            get => _price; 
            set { _price = value; OnPropertyChanged(nameof(Price)); } 
        }

        public int CategoryId 
        { 
            get => _categoryId; 
            set { _categoryId = value; OnPropertyChanged(nameof(CategoryId)); } 
        }
    }

    [Table("Categories")]
    public class Category : BaseEntity
    {
        private int _id;
        private string _name = string.Empty;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id 
        { 
            get => _id; 
            set { _id = value; OnPropertyChanged(nameof(Id)); } 
        }

        [Column("CategoryName")]
        public string Name 
        { 
            get => _name; 
            set { _name = value; OnPropertyChanged(nameof(Name)); } 
        }
    }
}
