export function fieldErrors(errors: Record<string, string[]>, field: string): string[] {
  const key = Object.keys(errors).find(name => name.toLowerCase() === field.toLowerCase());
  return key ? errors[key] : [];
}

export function FieldError({ errors, field }: { errors: Record<string, string[]>; field: string }) {
  const messages = fieldErrors(errors, field);
  return <span id={`${field}-error`} className="field-error">{messages.join(" ")}</span>;
}
