using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class ProductsController : AdminBaseController
{
    private readonly ApiClient _api;

    public ProductsController(ApiClient api)
    {
        _api = api;
    }

    private async Task PopulateLookupsAsync()
    {
        ViewBag.Categories = await _api.GetAsync<List<CategoryDto>>("api/categories") ?? new();
        ViewBag.Brands     = await _api.GetAsync<List<BrandDto>>("api/brands") ?? new();
        ViewBag.SeriesList = await _api.GetAsync<List<SeriesDto>>("api/series") ?? new();
        ViewBag.Suppliers  = await _api.GetAsync<List<SupplierDto>>("api/suppliers") ?? new();
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? search = null, int? categoryId = null, string? sort = null)
    {
        var qs = $"api/products?page={page}&pageSize=20";
        if (categoryId.HasValue) qs += $"&categoryId={categoryId.Value}";
        if (!string.IsNullOrWhiteSpace(search)) qs += $"&search={Uri.EscapeDataString(search.Trim())}";
        if (!string.IsNullOrWhiteSpace(sort)) qs += $"&sort={Uri.EscapeDataString(sort.Trim())}";

        var paged = await _api.GetAsync<PagedResult<ProductDto>>(qs) ?? new();
        ViewBag.Categories = await _api.GetAsync<List<CategoryDto>>("api/categories") ?? new();
        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId;
        ViewBag.Sort = sort;

        return View(paged);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateLookupsAsync();
        var vm = new ProductFormVm();
        return IsAjax() ? PartialView("_ProductForm", vm) : View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormVm vm)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync();
            return IsAjax() ? PartialView("_ProductForm", vm) : View(vm);
        }

        var dto = new CreateProductDto
        {
            CategoryId = vm.CategoryId,
            BrandId = vm.BrandId,
            SeriesId = vm.SeriesId,
            SupplierId = vm.SupplierId,
            Name = vm.Name,
            Slug = vm.Slug,
            SKU = vm.SKU,
            ShortDescription = vm.ShortDescription,
            Description = vm.Description,
            Grade = vm.Grade,
            Scale = vm.Scale,
            Material = vm.Material,
            Price = vm.Price,
            SalePrice = vm.SalePrice,
            OldPrice = vm.OldPrice,
            DiscountPercent = vm.DiscountPercent,
            StockQuantity = vm.StockQuantity,
            ProductStatus = vm.ProductStatus,
            IsFeatured = vm.IsFeatured,
            IsPreOrder = vm.IsPreOrder
        };

        var (ok, _, error) = await _api.PostAsync<ProductDto>("api/products", dto);
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã tạo sản phẩm.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không tạo được sản phẩm.");
        await PopulateLookupsAsync();
        return IsAjax() ? PartialView("_ProductForm", vm) : View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await _api.GetAsync<ProductDetailDto>($"api/products/{id}");
        if (p is null) return NotFound();

        ViewBag.Images = await _api.GetAsync<List<ProductImageDto>>($"api/products/{id}/images") ?? new();
        ViewBag.Variants = await _api.GetAsync<List<ProductVariantDto>>($"api/products/{id}/variants?all=true") ?? new();

        var vm = new ProductFormVm
        {
            Id = p.Id,
            CategoryId = p.CategoryId,
            BrandId = p.BrandId,
            SeriesId = p.SeriesId,
            SupplierId = p.SupplierId,
            Name = p.Name,
            Slug = p.Slug,
            SKU = p.SKU,
            ShortDescription = p.ShortDescription,
            Description = p.Description,
            Grade = p.Grade,
            Scale = p.Scale,
            Material = p.Material,
            Price = p.Price,
            SalePrice = p.SalePrice,
            OldPrice = p.OldPrice,
            DiscountPercent = p.DiscountPercent,
            StockQuantity = p.StockQuantity,
            ProductStatus = p.ProductStatus,
            IsFeatured = p.IsFeatured,
            IsPreOrder = p.IsPreOrder,
            PrimaryImageUrl = p.PrimaryImageUrl
        };

        await PopulateLookupsAsync();
        return IsAjax() ? PartialView("_ProductForm", vm) : View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormVm vm)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync();
            ViewBag.Images = await _api.GetAsync<List<ProductImageDto>>($"api/products/{id}/images") ?? new();
            return IsAjax() ? PartialView("_ProductForm", vm) : View(vm);
        }

        var dto = new UpdateProductDto
        {
            CategoryId = vm.CategoryId,
            BrandId = vm.BrandId,
            SeriesId = vm.SeriesId,
            SupplierId = vm.SupplierId,
            Name = vm.Name,
            Slug = vm.Slug,
            SKU = vm.SKU,
            ShortDescription = vm.ShortDescription,
            Description = vm.Description,
            Grade = vm.Grade,
            Scale = vm.Scale,
            Material = vm.Material,
            Price = vm.Price,
            SalePrice = vm.SalePrice,
            OldPrice = vm.OldPrice,
            DiscountPercent = vm.DiscountPercent,
            StockQuantity = vm.StockQuantity,
            ProductStatus = vm.ProductStatus,
            IsFeatured = vm.IsFeatured,
            IsPreOrder = vm.IsPreOrder
        };

        var (ok, _, error) = await _api.PutAsync<ProductDto>($"api/products/{id}", dto);
        if (ok)
        {
            if (IsAjax()) return Json(new { success = true });
            TempData["Success"] = "Đã cập nhật sản phẩm.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, error ?? "Không cập nhật được.");
        await PopulateLookupsAsync();
        ViewBag.Images = await _api.GetAsync<List<ProductImageDto>>($"api/products/{id}/images") ?? new();
        return IsAjax() ? PartialView("_ProductForm", vm) : View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _api.DeleteAsync($"api/products/{id}");
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa sản phẩm." : (error ?? "Không xóa được.");
        return RedirectToAction(nameof(Index));
    }

    // ---- Ảnh sản phẩm (Sprint B4) — chỉ có ở form Sửa: sản phẩm mới tạo chưa có Id để gắn ảnh vào. ----

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadImage(int id, IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return Json(new { success = false, message = "Vui lòng chọn file ảnh." });

        var (ok, image, error) = await _api.PostFileAsync<ProductImageDto>($"api/products/{id}/images", file);
        if (!ok || image is null)
            return Json(new { success = false, message = error ?? "Tải ảnh lên thất bại." });

        return Json(new { success = true, image = new { image.Id, imageUrl = image.ImageUrl, image.IsPrimary } });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(int id, int imageId)
    {
        var (ok, error) = await _api.DeleteAsync($"api/products/{id}/images/{imageId}");
        return Json(new { success = ok, message = ok ? null : (error ?? "Không xóa được ảnh.") });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPrimaryImage(int id, int imageId)
    {
        var (ok, _, error) = await _api.PutAsync<object>($"api/products/{id}/images/{imageId}/primary", new { });
        return Json(new { success = ok, message = ok ? null : (error ?? "Không đặt được ảnh chính.") });
    }


    // ---- Biến thể hàng mới (Phiên bản × Màu) — gọi từ khu "Biến thể" trong modal Sửa sản phẩm ----

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveVariant(int id, int? variantId, string? edition, string? color, string? sku,
        decimal? price, decimal? salePrice, int stockQuantity, bool isActive, int position)
    {
        var body = new { edition, color, sku, price, salePrice, stockQuantity, isActive, position };
        var (ok, _, error) = variantId.HasValue
            ? await _api.PutAsync<ProductVariantDto>($"api/products/{id}/variants/{variantId}", body)
            : await _api.PostAsync<ProductVariantDto>($"api/products/{id}/variants", body);
        return Json(new { success = ok, message = ok ? null : (error ?? "Không lưu được biến thể.") });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVariant(int id, int variantId)
    {
        var (ok, error) = await _api.DeleteAsync($"api/products/{id}/variants/{variantId}");
        return Json(new { success = ok, message = ok ? null : (error ?? "Không xóa được biến thể.") });
    }


    /// <summary>Xuất CSV theo đúng bộ lọc đang áp dụng ở trang danh sách.</summary>
    [HttpGet]
    public async Task<IActionResult> Export(string? search = null, int? categoryId = null, string? sort = null)
    {
        var url = AdminExport.Url("api/products",
            ("search", search), ("categoryId", categoryId?.ToString()), ("sort", string.IsNullOrWhiteSpace(sort) ? "newest" : sort));
        var items = await AdminExport.FetchAllAsync<ProductDto>(_api, url);
        var categories = (await _api.GetAsync<List<CategoryDto>>("api/categories") ?? new()).ToDictionary(c => c.Id, c => c.Title);

        return AdminExport.Csv(this, "san-pham",
            new[] { "Id", "Tên sản phẩm", "SKU", "Danh mục", "Grade", "Tỉ lệ", "Giá gốc (đ)", "Giá bán (đ)", "Tồn kho", "Đã bán", "Trạng thái" },
            items.Select(p => new object?[]
            {
                p.Id, p.Name, p.SKU, categories.GetValueOrDefault(p.CategoryId), p.Grade, p.Scale,
                p.Price, p.SalePrice ?? p.Price, p.StockQuantity, p.SoldCount, p.ProductStatus
            }));
    }
}
