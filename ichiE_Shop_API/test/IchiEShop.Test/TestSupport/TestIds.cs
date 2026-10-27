namespace IchiEShop.Test.TestSupport;

/// <summary>Id cho dòng bản sao danh mục (CatalogProducts / CatalogVariants / CatalogCategories) — Id do Catalog cấp, CSDL Core
/// không tự sinh nên test phải tự đặt.</summary>
public static class TestIds
{
    private static int _next = 1000;
    public static int Next() => Interlocked.Increment(ref _next);
}
