/*

variable "environment" {
  type = string
}

variable "access_key" {
  type = string
}

variable "secret_key" {
  type = string
}
*/

variable "region" {
  type = string
}

variable "project_name" {
  type = string
}

variable "vpc_cidr" {
  type = string
}

variable "no_availability_zones" {
  type = number

  validation {
    condition     = var.no_availability_zones >= 2
    error_message = "Use at least 2 availability zones."
  }
}

variable "db_port" {
  type = number
}

variable "alb_listen_ports" {
  type = list(number)
}

variable "container_ports" {
  type = list(number)
}

variable "services_endpoint" {
  type = set(string)
}
