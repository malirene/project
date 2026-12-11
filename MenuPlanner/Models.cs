using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace MenuPlanner
{
    //определение списка приёмов пищи
    public enum MealType
    {
        Breakfast,
        Lunch,
        Dinner,
        Snack
    }

    //определение списка диет
    public enum DietaryTag
    {
        None,
        Vegetarian,
        Vegan,
        GlutenFree,
        LactoseFree
    }

    public interface INutritional
    {
        double GetTotalCalories();
        double GetTotalProteins();
        double GetTotalFats();
        double GetTotalCarbs();
    }

    public interface IDishRepository
    {
        Dish? GetById(int id);
        List<Dish> GetAll();
        void Add(Dish dish);
        void Update(Dish dish);
        void Delete(int id);
    }

    public interface IMenuRepository
    {
        DailyMenu? GetByDate(DateTime date);
        List<DailyMenu> GetAll();
        void Save(DailyMenu menu);
    }

    //класс описывает продукт и его кбжу. связывание с таблицей в PostgreSQL
    [Table("ingredients")]
    public class Ingredient
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("name")]
        public string Name { get; set; } = string.Empty;

        [Column("calories_per_100g")]
        public double CaloriesPer100g { get; set; }

        [Column("proteins_per_100g")]
        public double ProteinsPer100g { get; set; }

        [Column("fats_per_100g")]
        public double FatsPer100g { get; set; }

        [Column("carbs_per_100g")]
        public double CarbsPer100g { get; set; }

        [Column("allergen_tag")]
        public string? AllergenTag { get; set; }
    }

    //таблица связывает блюдо, продукт, а также сколько продукта нужно
    [Table("dish_ingredients")]
    public class DishIngredient
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("dish_id")]
        public int DishId { get; set; }
        public Dish Dish { get; set; } = null!;

        [Column("ingredient_id")]
        public int IngredientId { get; set; }
        public Ingredient Ingredient { get; set; } = null!;

        [Column("weight_grams")]
        public double WeightGrams { get; set; }
    }

    //базовый класс блюда
    [Table("dishes")]
    public abstract class Dish : INutritional
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("name")]
        public string Name { get; set; } = string.Empty;

        [Column("meal_type")]
        public MealType RecommendedMealType { get; set; }

        [Column("dietary_tag")]
        public DietaryTag Tag { get; set; }

        private readonly List<DishIngredient> _ingredients = new();
        public IReadOnlyList<DishIngredient> Ingredients => _ingredients.AsReadOnly();

        public static int TotalCreatedDishes { get; private set; }

        public static int GetTotalCreatedDishes()
        {
            return TotalCreatedDishes;
        }

        protected Dish()
        {
            TotalCreatedDishes++;
        }

        public void AddIngredient(DishIngredient ingredient)
        {
            if (ingredient != null)
            {
                _ingredients.Add(ingredient);
            }
        }

        public void AddIngredients(IEnumerable<DishIngredient> ingredients)
        {
            if (ingredients != null)
            {
                _ingredients.AddRange(ingredients);
            }
        }

        public virtual double GetTotalCalories()
        {
            return _ingredients.Sum(i => (i.Ingredient.CaloriesPer100g * i.WeightGrams) / 100.0);
        }

        public virtual double GetTotalProteins()
        {
            return _ingredients.Sum(i => (i.Ingredient.ProteinsPer100g * i.WeightGrams) / 100.0);
        }

        public virtual double GetTotalFats()
        {
            return _ingredients.Sum(i => (i.Ingredient.FatsPer100g * i.WeightGrams) / 100.0);
        }

        public virtual double GetTotalCarbs()
        {
            return _ingredients.Sum(i => (i.Ingredient.CarbsPer100g * i.WeightGrams) / 100.0);
        }

        public abstract string GetCookingInstructions();
    }

    public class HotDish : Dish
    {
        [Column("cooking_temp")]
        public int CookingTemperature { get; set; } = 180;

        [Column("cooking_minutes")]
        public int CookingTimeMinutes { get; set; } = 30;

        public override string GetCookingInstructions()
        {
            return $"Готовить при {CookingTemperature}°C около {CookingTimeMinutes} минут";
        }
    }

    public class ColdSalad : Dish
    {
        [Column("dressing")]
        public string DressingType { get; set; } = "Оливковое масло";

        public override string GetCookingInstructions()
        {
            return $"Нарезать ингредиенты, заправить ({DressingType}) и перемешать";
        }
    }

    public class Beverage : Dish
    {
        [Column("volume_ml")]
        public int VolumeMl { get; set; } = 250;

        public override string GetCookingInstructions()
        {
            return $"Смешать ингредиенты. Порция: {VolumeMl} мл";
        }
    }

    //меню на день хранит список выбранных блюд
    [Table("daily_menus")]
    public class DailyMenu : INutritional
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("menu_date")]
        public DateTime Date { get; set; }

        private readonly List<Dish> _dishes = new();
        public IReadOnlyList<Dish> Dishes => _dishes.AsReadOnly();

        public void AddDish(Dish dish)
        {
            if (dish != null && !_dishes.Contains(dish))
            {
                _dishes.Add(dish);
            }
        }

        public void SetDishes(IEnumerable<Dish> dishes)
        {
            _dishes.Clear();
            if (dishes != null)
            {
                _dishes.AddRange(dishes);
            }
        }

        public double GetTotalCalories() => _dishes.Sum(d => d.GetTotalCalories());
        public double GetTotalProteins() => _dishes.Sum(d => d.GetTotalProteins());
        public double GetTotalFats() => _dishes.Sum(d => d.GetTotalFats());
        public double GetTotalCarbs() => _dishes.Sum(d => d.GetTotalCarbs());
    }

    //позиция в списке покупок с указанием блюд, куда входит продукт
    public class ShoppingListItem
    {
        public string IngredientName { get; set; } = string.Empty;
        public double TotalWeightGrams { get; set; }
        public List<string> UsedInDishes { get; set; } = new();
    }

    public class UserDietaryConstraints
    {
        public double MaxDailyCalories { get; set; } = 2200;
        public DietaryTag? RequiredTag { get; set; }
        public List<string> ExcludedAllergens { get; set; } = new();
    }
}

