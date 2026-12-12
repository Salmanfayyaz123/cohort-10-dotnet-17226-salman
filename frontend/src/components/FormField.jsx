// A label + input pair; the id is also used as the input's name
export function FormField({ id, label, hint, ...inputProps }) {
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <input id={id} name={id} {...inputProps} />
      {hint && <small className="hint">{hint}</small>}
    </div>
  )
}