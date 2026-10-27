using IchiEShop.Catalog.Application.Common;
using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.Catalog.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
        => _productService = productService;

    // GET: api/products?page=1&pageSize=12&categoryId=&search=&sort=
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PagedResult<ProductDto>))]
    public async Task<ActionResult<PagedResult<ProductDto>>> GetProducts([FromQuery] ProductQueryParams query)
        => Ok(await _productService.GetPagedAsync(query));

    // GET: api/products/facets — Grade/Scale thật có trong toàn bộ danh mục, để dựng dropdown lọc (Sprint B2, R10)
    [HttpGet("facets")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ProductFacetsDto))]
    public async Task<ActionResult<ProductFacetsDto>> GetFacets()
        => Ok(await _productService.GetFacetsAsync());

    // GET: api/products/5
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ProductDetailDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDetailDto>> GetProduct(int id)
    {
        var dto = await _productService.GetDetailAsync(id);
        return dto is null ? NotFound() : Ok(dto);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ProductDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductDto dto)
    {
        var created = await _productService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetProduct), new { id = created.Id }, created);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ProductDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductDto>> Update(int id, [FromBody] UpdateProductDto dto)
    {
        var updated = await _productService.UpdateAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var ok = await _productService.SoftDeleteAsync(id);
        return ok ? Ok() : NotFound();
    }

    // ---- Ảnh sản phẩm (Sprint B4) ----

    [Authorize(Roles = "Admin,Staff")]
    [HttpGet("{id:int}/images")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IReadOnlyList<ProductImageDto>))]
    public async Task<ActionResult<IReadOnlyList<ProductImageDto>>> GetImages(int id)
        => Ok(await _productService.GetImagesAsync(id));

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost("{id:int}/images")]
    [RequestSizeLimit(ImageUploadPolicy.MaxSizeBytes + 1024)]   // dư chút cho phần header của multipart — file quá cỡ vẫn bị chặn ở ImageUploadPolicy.Validate
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ProductImageDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductImageDto>> UploadImage(int id, IFormFile? file)
    {
        if (file is null || file.Length == 0)
            throw new BusinessException("Chưa chọn file ảnh.");

        await using var stream = file.OpenReadStream();
        var image = await _productService.AddImageAsync(id, stream, file.ContentType, file.Length);
        return CreatedAtAction(nameof(GetImages), new { id }, image);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpDelete("{id:int}/images/{imageId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteImage(int id, int imageId)
    {
        await _productService.DeleteImageAsync(id, imageId);
        return Ok();
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}/images/{imageId:int}/primary")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetPrimaryImage(int id, int imageId)
    {
        await _productService.SetPrimaryImageAsync(id, imageId);
        return Ok();
    }

    /// <summary>
    /// Phát lại thông tin mọi sản phẩm cho Inventory service (microservice G3) — dùng khi kho bị thiếu sản phẩm (vd CSDL kho
    /// tạo sau danh mục). Sản phẩm kho đã có chỉ được cập nhật tên/SKU; tồn không đổi.
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("catalog-sync")]
    public async Task<ActionResult<object>> CatalogSync() =>
        Ok(new { published = await _productService.PublishCatalogSnapshotAsync() });

    // ---- Biến thể hàng mới (Phiên bản × Màu) ----

    /// <summary>Biến thể của sản phẩm. Khách chỉ thấy biến thể đang bật; Admin/Staff thêm ?all=true để thấy cả biến thể tắt.</summary>
    [HttpGet("{id:int}/variants")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IReadOnlyList<ProductVariantDto>))]
    public async Task<ActionResult<IReadOnlyList<ProductVariantDto>>> GetVariants(int id, [FromQuery] bool all = false)
    {
        var includeInactive = all && (User.IsInRole("Admin") || User.IsInRole("Staff"));
        return Ok(await _productService.GetVariantsAsync(id, includeInactive));
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost("{id:int}/variants")]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ProductVariantDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductVariantDto>> AddVariant(int id, [FromBody] UpsertProductVariantDto dto)
    {
        var v = await _productService.AddVariantAsync(id, dto);
        return CreatedAtAction(nameof(GetVariants), new { id }, v);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPut("{id:int}/variants/{variantId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ProductVariantDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductVariantDto>> UpdateVariant(int id, int variantId, [FromBody] UpsertProductVariantDto dto)
    {
        var v = await _productService.UpdateVariantAsync(id, variantId, dto);
        return v is null ? NotFound() : Ok(v);
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpDelete("{id:int}/variants/{variantId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteVariant(int id, int variantId)
        => await _productService.DeleteVariantAsync(id, variantId) ? Ok() : NotFound();
}
