variable "project_name" {
  type = string
}

variable "task_cpu" {
  type = number
}

variable "task_memory" {
  type = number
}

variable "execution_role_arn" {
  type = string
}

variable "task_role_arn" {
  type = string
}
variable "image" {
  type = string
}


variable "environment" {
  type = string

  validation {
    condition     = contains(["Development", "Staging", "Production"], var.environment)
    error_message = "Use Development, Staging or Production."
  }
}

variable "task_count" {
  type = number
}
variable "task_publicity" {
  type = bool
}
variable "autoscaling_min_capacity" {
  type = number
}
variable "autoscaling_max_capacity" {
  type = number
}

variable "target_Cpu_percent" {
  type = number
}
variable "scale_out_cooldown" {
  type = number
}
variable "scale_in_cooldown" {
  type = number
}

variable "app_subnets_id" {
  type = list(string)
}

variable "app_security_group_id" {
  type = string
}

variable "appConfigApplicationId" {
  type = string
}

variable "appConfigEnvironmentId" {
  type = string
}

variable "appConfigProfileId" {
  type = string
}

variable "databaseUser" {
  type = string
}

variable "db_password_secret_arn" {
  type = string
}

#load balancer

variable "public_subnets_ids" {
  type = list(string)
}

variable "alb_security_group_id" {
  type = string
}

variable "vpc_id" {
  type = string
}

variable "tg_protocol" {
  type = string
}


variable "routes" {
  type = map(number) # listener port => container 
}

variable "alb_listen_protocol" {
  type = string
}

variable "alb_healthcheck_path" {
  type = string
}

variable "alb_healthcheck_statuscode" {
  type = string
}