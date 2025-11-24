using AutoMapper;
using PaymentService.DTOs.Responses;
using PaymentService.Entities;

namespace PaymentService.Mapping;

public class PaymentMappingProfile : Profile
{
    public PaymentMappingProfile()
    {
        CreateMap<Payment, PaymentResponse>()
            .ForMember(dst => dst.Status, opt => opt.MapFrom(src => src.Status.ToString()));
    }
}
