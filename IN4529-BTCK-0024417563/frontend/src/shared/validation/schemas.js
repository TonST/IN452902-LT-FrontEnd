import { z } from 'zod';

/**
 * Schema kiểm tra dữ liệu phía Client với Zod (CodeLab IN4529 Bài 5).
 */
export const phoneSchema = z
  .string()
  .trim()
  .regex(/^\d{9,12}$/, 'Số điện thoại phải gồm từ 9 đến 12 chữ số.');

export const strongPasswordSchema = z
  .string()
  .min(8, 'Mật khẩu phải có tối thiểu 8 ký tự.')
  .regex(/[A-Z]/, 'Mật khẩu phải chứa ít nhất 1 chữ cái in hoa.')
  .regex(/\d/, 'Mật khẩu phải chứa ít nhất 1 chữ số.');

export const loginSchema = z.object({
  phone: phoneSchema,
  password: z.string().min(1, 'Vui lòng nhập mật khẩu.')
});

export const registerSchema = z.object({
  phone: phoneSchema,
  password: strongPasswordSchema,
  fullName: z.string().trim().min(2, 'Họ tên phải có ít nhất 2 ký tự.'),
  role: z.enum(['Customer', 'Restaurant', 'Driver']),
  vehicleType: z.string().optional(),
  plateNumber: z.string().optional(),
  restaurantName: z.string().optional(),
  restaurantAddress: z.string().optional()
}).superRefine((val, ctx) => {
  if (val.role === 'Driver' && (!val.plateNumber || !val.plateNumber.trim())) {
    ctx.addIssue({ code: z.ZodIssueCode.custom, path: ['plateNumber'], message: 'Tài xế bắt buộc nhập biển số xe.' });
  }
});

/** QT03 (ĐT18): Mã xác nhận giao hàng gồm đúng 6 chữ số */
export const deliveryPinSchema = z
  .string()
  .trim()
  .regex(/^\d{6}$/, 'Mã xác nhận giao hàng phải gồm đúng 6 chữ số (QT03).');

export const reviewSchema = z.object({
  restaurantRating: z.number().int().min(1).max(5),
  driverRating: z.number().int().min(1).max(5),
  comment: z.string().trim().max(500, 'Nhận xét tối đa 500 ký tự.')
});

export function validateOrMessage(schema, data) {
  const result = schema.safeParse(data);
  if (result.success) return { ok: true, data: result.data, error: null };
  const first = result.error.issues[0];
  return { ok: false, data: null, error: first?.message || 'Dữ liệu không hợp lệ.' };
}
