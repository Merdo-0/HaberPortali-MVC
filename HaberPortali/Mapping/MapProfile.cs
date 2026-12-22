using AutoMapper;
using HaberPortali.Models.Entities;
using HaberPortali.Models.ViewModels;

namespace HaberPortali.Mapping
{
    public class MapProfile : Profile
    {
        public MapProfile()
        {
            // Category <-> CategoryViewModel
            CreateMap<Category, CategoryViewModel>()
                .ForMember(dest => dest.NewsCount,
                    opt => opt.MapFrom(src => src.NewsList != null ? src.NewsList.Count : 0));

            CreateMap<CategoryViewModel, Category>()
                .ForMember(dest => dest.NewsList, opt => opt.Ignore());

            // News <-> NewsViewModel
            CreateMap<News, NewsViewModel>()
                .ForMember(dest => dest.CategoryName,
                    opt => opt.MapFrom(src => src.Category != null ? src.Category.Name : string.Empty))
                .ForMember(dest => dest.AuthorName,
                    opt => opt.MapFrom(src => src.User != null ? src.User.FullName : string.Empty))
                .ForMember(dest => dest.ImageFile, opt => opt.Ignore())
                .ForMember(dest => dest.Categories, opt => opt.Ignore());

            CreateMap<NewsViewModel, News>()
                .ForMember(dest => dest.Category, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Comments, opt => opt.Ignore())
                .ForMember(dest => dest.Bookmarks, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.ViewCount, opt => opt.Ignore())
                .ForMember(dest => dest.LikeCount, opt => opt.Ignore())
                .ForMember(dest => dest.ImageUrl, opt => opt.Ignore());

            // ToDo <-> ToDoViewModel
            CreateMap<ToDo, ToDoViewModel>()
                .ForMember(dest => dest.AssignedUserName,
                    opt => opt.MapFrom(src => src.User != null ? src.User.FullName : "Atanmadı"))
                .ForMember(dest => dest.Users, opt => opt.Ignore());

            CreateMap<ToDoViewModel, ToDo>()
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore());
        }
    }
}