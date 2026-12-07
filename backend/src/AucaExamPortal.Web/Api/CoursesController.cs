using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application;
using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AucaExamPortal.Web.Api;

[ApiController]
[Route("api/v1/courses")]
[Authorize(Policy = Roles.Administrator)]
[ServiceFilter<ApiAntiforgeryFilter>]
public sealed class CoursesController(CourseService courses) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedList<CourseListItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(int page = 1, [StringLength(100)] string? search = null,
        CancellationToken cancellationToken = default) =>
        Ok(await courses.ListAllAsync(page, cancellationToken, search));

    [HttpGet("departments")]
    [ProducesResponseType<IReadOnlyList<DepartmentOptionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Departments(CancellationToken cancellationToken) =>
        Ok(await courses.ListDepartmentsAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<CourseDetailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var course = await courses.GetDetailsAsync(id, cancellationToken);
        return course is null ? NotFound() : Ok(course);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateCourseInput input, CancellationToken cancellationToken)
    {
        var created = await courses.CreateAsync(new CreateCourseRequest(input.DepartmentId, input.Code, input.Title, input.Credits), cancellationToken);
        if (created.Succeeded)
        {
            return CreatedAtAction(nameof(Details), new { id = created.Value }, new { id = created.Value });
        }
        var problem = Problem(statusCode: StatusCodes.Status422UnprocessableEntity,
            title: "The course could not be added.", detail: created.Error);
        ((ProblemDetails)problem.Value!).Extensions["code"] = "course.creation_refused";
        return problem;
    }

    public sealed record CreateCourseInput(
        [Range(1, int.MaxValue, ErrorMessage = "Choose the department that offers this course.")] int DepartmentId,
        [Required(ErrorMessage = "Enter the course code.")]
        [StringLength(Course.MaxCodeLength, ErrorMessage = "Keep the course code to 16 characters or fewer.")] string Code,
        [Required(ErrorMessage = "Enter the course title.")]
        [StringLength(Course.MaxTitleLength, ErrorMessage = "Keep the course title to 200 characters or fewer.")] string Title,
        [Range(1, 30, ErrorMessage = "Credits must be a whole number from 1 to 30.")] int Credits);
}
