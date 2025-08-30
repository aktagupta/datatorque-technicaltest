import { Sun, Wind, CloudRain, Snowflake } from "lucide-react";
import { type SimpleCondition } from "../lib/api";

export function IconFor({ condition, className = "h-8 w-8" }: { condition: SimpleCondition; className?: string }) {
  switch (condition) {
    case "Sunny":   return <Sun className={className} />;
    case "Windy":   return <Wind className={className} />;
    case "Rainy":   return <CloudRain className={className} />;
    case "Snowing": return <Snowflake className={className} />;
  }
}
