import type { HTMLProps } from "react";

export function Field(props: HTMLProps<HTMLInputElement>) {
  const { className = "", ...rest } = props;
  return (
    <input
      {...rest}
      className={
        "w-full rounded-xl border border-slate-300 bg-white px-4 py-3 text-slate-900 shadow-soft outline-none ring-0 focus:border-slate-400 " +
        className
      }
    />
  );
}
