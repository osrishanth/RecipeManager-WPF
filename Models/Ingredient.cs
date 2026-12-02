namespace RecipeManager.Models;

public class Ingredient
{
    public int IngredientId { get; set; }
    public string IngredientName { get; set; } = string.Empty;
    public string DefaultUnit { get; set; } = string.Empty;
    public IngredientCategory IngredientCategory { get; set; } = IngredientCategory.Other;
}
