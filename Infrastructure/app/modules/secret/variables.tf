variable "project_name" {
  type = string
}


variable "environment" {
  type = string

  validation {
    condition     = contains(["Development", "Staging", "Production"], var.environment)
    error_message = "Use Development, Staging or Production."
  }
}

variable "db_password" {
  type      = string
  sensitive = true
}